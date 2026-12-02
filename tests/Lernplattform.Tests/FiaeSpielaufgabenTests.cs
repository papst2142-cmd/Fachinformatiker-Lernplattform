using System.IO.Compression;
using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-498 Punkt 4 / P12-510: die FIAE-Spielaufgaben (Quelle <c>inhalte_csharp/spiel_fr/ae/spiel.json</c>, im Paket
/// <c>lernen_ae_7</c> als Abschnitt spiel). Abnahmesaetze: (1) die Quelle besteht die Ladepruefung des Spiels mit den
/// FIAE-Lerninhalten ohne einen Fund (Gegenprobe: ein kaputter Eintrag wird gefunden); (2) genau 150 Auftraege, 130 Vorlagen und
/// 50 Zwischenfaelle, alle mit Kennung <c>ae:</c>, die Kampagne als Kette von 18 Auftraegen; (3) das echte Paket traegt die Quelle
/// bytegleich und ist gut; (4) ein FIAE-Spielstand bekommt die Aufgaben dazu, FISI bleibt genau gleich; (5) Weisung P12-511
/// Regel C: Auftraggeber und jeder Name im Ticket sind am Tag des Eintrags im Spiel da (aus den echten Personen-Daten).
/// </summary>
public class FiaeSpielaufgabenTests
{
    private static readonly string Quelle = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "spiel_fr", "ae", "spiel.json");
    private static readonly string EchtPaket = Path.Combine(Pfade.Wurzel, "tests/Lernplattform.Tests/Testdaten/pakete_echt/lernen_ae_7.fipaket");

    /// <summary>Lerninhalte wie in einem FIAE-Spielstand: inhalte/ plus die FIAE-Eintraege aus inhalte_csharp/lernen.</summary>
    private static readonly Lazy<Lerninhalte> LernenAe = new(() =>
    {
        var ordner = Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen");
        return Lerninhalte.MitLernen(Lerninhalte.Laden(Pfade.Inhalte),
            n => File.Exists(Path.Combine(ordner, n + ".json")) ? File.ReadAllBytes(Path.Combine(ordner, n + ".json")) : null, ["ae"]);
    });

    private static FachrichtungsSpiel.Abschnitt Lesen(byte[] bytes)
    {
        var (wert, gruende) = FachrichtungsSpiel.Lesen(bytes, "ae");
        Assert.Empty(gruende);
        return Assert.IsType<FachrichtungsSpiel.Abschnitt>(wert);
    }

    [Fact]
    public void Quelle_LadepruefungOhneFund_MitGegenprobe()
    {
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        Assert.Empty(FachrichtungsSpiel.Pruefen(SpielInhaltTests.Inhalt, abschnitt, LernenAe.Value));
        // Gegenprobe: dieselbe Quelle mit einem angehaengten Auftrag unbekannten Typs wird gefunden
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllBytes(Quelle))!.AsObject();
        var kaputt = json["aufgaben"]![0]!.DeepClone().AsObject();
        kaputt["id"] = "ae:gegenprobe";
        kaputt["typ"] = "gibtsnicht";
        json["aufgaben"]!.AsArray().Add(kaputt);
        var schlecht = Lesen(Encoding.UTF8.GetBytes(json.ToJsonString()));
        Assert.Contains(FachrichtungsSpiel.Pruefen(SpielInhaltTests.Inhalt, schlecht, LernenAe.Value),
            f => f.Contains("ae:gegenprobe", StringComparison.Ordinal) && f.Contains("unbekannter Typ", StringComparison.Ordinal));
    }

    [Fact]
    public void Quelle_ZahlenJeArt_KennungAe_KampagneAlsKette()
    {
        using var doc = System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Quelle));
        var w = doc.RootElement;
        Assert.Equal(150, w.GetProperty("aufgaben").GetArrayLength());
        Assert.Equal(130, w.GetProperty("aufgaben_vorlagen").GetProperty("vorlagen").GetArrayLength());
        Assert.Equal(50, w.GetProperty("zwischenfaelle").GetArrayLength());
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        // aufgeloest: 150 Auftraege und 349 Vorlagen-Varianten
        Assert.Equal(499, abschnitt.Aufgaben.Count);
        Assert.Equal(50, abschnitt.Zwischenfaelle.Count);
        Assert.All(abschnitt.Aufgaben.Concat(abschnitt.Zwischenfaelle), a => Assert.StartsWith("ae:", Py.Str(a["id"]), StringComparison.Ordinal));
        // Kampagne: 18 Auftraege ae:kmp-<phase>-..., 6 Phasen, jeder ab dem zweiten folgt genau dem vorigen
        var kampagne = abschnitt.Aufgaben.Where(a => Py.Str(a["id"]).StartsWith("ae:kmp-", StringComparison.Ordinal)).ToList();
        Assert.Equal(18, kampagne.Count);
        Assert.Equal(6, kampagne.Select(a => Py.Str(a["id"])[7]).Distinct().Count());
        Assert.False(Py.Hat(kampagne[0], "nach"));
        for (var i = 1; i < kampagne.Count; i++)
        {
            Assert.Equal(Py.Str(kampagne[i - 1]["id"]), Py.Str(kampagne[i]["nach"]));
        }
    }

    [Fact]
    public void EchtesPaket_TraegtQuelleBytegleich_UndIstGut()
    {
        using var zip = ZipFile.OpenRead(EchtPaket);
        var eintrag = zip.GetEntry(FachrichtungsSpiel.Datei);
        Assert.NotNull(eintrag);
        using var ms = new MemoryStream();
        using (var s = eintrag.Open())
        {
            s.CopyTo(ms);
        }
        Assert.Equal(File.ReadAllBytes(Quelle), ms.ToArray());
        var dateien = zip.Entries.ToDictionary(e => e.FullName, e =>
        {
            using var m = new MemoryStream();
            using var s = e.Open();
            s.CopyTo(m);
            return m.ToArray();
        });
        var gelesen = FachrichtungsPaket.Lesen(dateien, "ae", 7);
        Assert.Null(gelesen.Grund);
        // Welle A 1.38.0 (Weisung P12-526): das gelesene Paket traegt den Abschnitt fuer das Spiel (dieselben Eintraege wie die Quelle)
        var quelle = Lesen(File.ReadAllBytes(Quelle));
        var spiel = Assert.IsType<FachrichtungsSpiel.Abschnitt>(gelesen.Inhalt!.Spiel);
        Assert.Equal(quelle.Aufgaben.Select(a => PythonJson.Text(a)), spiel.Aufgaben.Select(a => PythonJson.Text(a)));
        Assert.Equal(quelle.Zwischenfaelle.Select(a => PythonJson.Text(a)), spiel.Zwischenfaelle.Select(a => PythonJson.Text(a)));
        // Gegenprobe: ohne spiel.json traegt das Paket keinen Abschnitt
        var ohneSpiel = new Dictionary<string, byte[]>(dateien);
        ohneSpiel.Remove(FachrichtungsSpiel.Datei);
        Assert.Null(FachrichtungsPaket.Lesen(ohneSpiel, "ae", 7).Inhalt!.Spiel);
        // Gegenprobe: dasselbe Paket mit verdorbener spiel.json ist ungueltig
        dateien[FachrichtungsSpiel.Datei] = Encoding.UTF8.GetBytes("{kaputt");
        Assert.NotNull(FachrichtungsPaket.Lesen(dateien, "ae", 7).Grund);
    }

    [Fact]
    public void Spielstand_FiaeBekommtAufgaben_FisiGleich()
    {
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        var inhalt = SpielInhaltTests.Inhalt;
        int Zahl(PyObjekt i, string liste) => SpielDaten.Liste(i[liste]).Count;
        var ae = FachrichtungsSpiel.InhaltFuer(inhalt, "ae", abschnitt);
        var aeOhne = FachrichtungsSpiel.InhaltFuer(inhalt, "ae", null);
        Assert.Equal(Zahl(aeOhne, "aufgaben") + 499, Zahl(ae, "aufgaben"));
        Assert.Equal(Zahl(aeOhne, "zwischenfaelle") + 50, Zahl(ae, "zwischenfaelle"));
        // FISI und eine andere Fachrichtung bleiben genau wie ohne Abschnitt
        Assert.Equal(PythonJson.Text(FachrichtungsSpiel.InhaltFuer(inhalt, Spielstaende.Fisi, null)),
            PythonJson.Text(FachrichtungsSpiel.InhaltFuer(inhalt, Spielstaende.Fisi, abschnitt)));
        Assert.Equal(PythonJson.Text(FachrichtungsSpiel.InhaltFuer(inhalt, "dv", null)),
            PythonJson.Text(FachrichtungsSpiel.InhaltFuer(inhalt, "dv", abschnitt)));
    }

    /// <summary>
    /// Weisung P12-511 Regel C: feste Ausnahmen (Name im Ticket ausdruecklich in der Vergangenheit). Nur mit Begruendung erweitern.
    /// </summary>
    private static readonly HashSet<(string Id, string Person)> NamenAusnahmen =
    [
        ("ae:oop-review-zugmeldung", "horst"),          // „hat die Leitstelle von Horst uebernommen“
        ("ae:wz-wartung-fremdbibliotheken", "frank"),   // „hat mir Frank dagelassen“
    ];

    /// <summary>Personen des Spiels mit Tag von/bis und Namensteilen (Kollegen und Personen der Kundenorte).</summary>
    private static Dictionary<string, (long Ab, long Bis, string[] Teile)> SpielPersonen()
    {
        var spiel = Path.Combine(Pfade.Inhalte, "spiel");
        var liste = new List<System.Text.Json.JsonElement>();
        liste.AddRange(System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.Combine(spiel, "kollegen.json"))).RootElement.EnumerateArray());
        foreach (var ort in System.Text.Json.JsonDocument.Parse(File.ReadAllBytes(Path.Combine(spiel, "kunden.json"))).RootElement
            .GetProperty("orte").EnumerateArray())
        {
            if (ort.TryGetProperty("personen", out var pers))
            {
                liste.AddRange(pers.EnumerateArray());
            }
        }
        static long Zahl(System.Text.Json.JsonElement e, string feld, long sonst) =>
            e.TryGetProperty(feld, out var w) && w.ValueKind == System.Text.Json.JsonValueKind.Number ? w.GetInt64() : sonst;
        return liste.ToDictionary(e => e.GetProperty("id").GetString()!, e => (Zahl(e, "ab_tag", 1), Zahl(e, "bis_tag", 999),
            e.GetProperty("name").GetString()!.Split(' ').Where(t => t.Length > 2 && !t.EndsWith('.')).ToArray()));
    }

    /// <summary>Regel C: Funde fuer Auftraggeber und Namen im Ticket (ganzes Wort) am Tag des Eintrags.</summary>
    private static List<string> PersonenFunde(IEnumerable<PyObjekt> eintraege)
    {
        var personen = SpielPersonen();
        var funde = new List<string>();
        foreach (var a in eintraege)
        {
            var id = Py.Str(a["id"]);
            var tag = Py.Hat(a, "ab_tag") ? Convert.ToInt64(a["ab_tag"], System.Globalization.CultureInfo.InvariantCulture) : 1L;
            var wer = Py.Str(a["auftraggeber"]);
            if (personen.TryGetValue(wer, out var p) && (tag < p.Ab || tag > p.Bis))
            {
                funde.Add(id + ": Auftraggeber " + wer + " an Tag " + tag);
            }
            var ticket = a["ticket"] is List<object?> zeilen ? string.Join("\n", zeilen.Select(z => Py.Str(z))) : Py.Str(a["ticket"]);
            foreach (var (pid, (ab, bis, teile)) in personen)
            {
                if ((tag >= ab && tag <= bis) || NamenAusnahmen.Contains((id.Split('#')[0], pid)))
                {
                    continue;
                }
                if (teile.Any(t => System.Text.RegularExpressions.Regex.IsMatch(ticket, @"(?<!\w)" + System.Text.RegularExpressions.Regex.Escape(t) + @"(?!\w)")))
                {
                    funde.Add(id + ": Name von " + pid + " im Ticket an Tag " + tag);
                }
            }
        }
        return funde;
    }

    [Fact]
    public void Personen_AmTagDesEintragsDa_MitGegenprobe()
    {
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        Assert.Empty(PersonenFunde(abschnitt.Aufgaben.Concat(abschnitt.Zwischenfaelle)));
        // Gegenprobe 1: ein Horst-Auftrag an Tag 49 ist rot (Horst bis Tag 48), an Tag 48 nicht
        var json = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllBytes(Quelle))!.AsObject();
        var horst = json["aufgaben"]![0]!.DeepClone().AsObject();
        horst["id"] = "ae:gegenprobe-horst";
        horst["auftraggeber"] = "horst";
        horst["raum"] = "leitstelle";
        horst["ticket"] = new System.Text.Json.Nodes.JsonArray("Probe.");
        horst["ab_tag"] = 49;
        // Gegenprobe 2: der Name Tim im Ticket an Tag 3 ist rot (Tim ab Tag 12)
        var tim = json["aufgaben"]![0]!.DeepClone().AsObject();
        tim["id"] = "ae:gegenprobe-tim";
        tim["ticket"] = new System.Text.Json.Nodes.JsonArray("Den Rest hat Tim schon getippt.");
        tim["ab_tag"] = 3;
        var probe = new System.Text.Json.Nodes.JsonObject
        {
            ["format"] = 1, ["fachrichtung"] = "ae", ["aufgaben"] = new System.Text.Json.Nodes.JsonArray(horst, tim),
        };
        var funde = PersonenFunde(Lesen(Encoding.UTF8.GetBytes(probe.ToJsonString())).Aufgaben);
        Assert.Equal(["ae:gegenprobe-horst: Auftraggeber horst an Tag 49", "ae:gegenprobe-tim: Name von tim im Ticket an Tag 3"], funde);
        horst["ab_tag"] = 48;
        tim["ab_tag"] = 12;
        var gut = new System.Text.Json.Nodes.JsonObject
        {
            ["format"] = 1, ["fachrichtung"] = "ae", ["aufgaben"] = new System.Text.Json.Nodes.JsonArray(horst.DeepClone(), tim.DeepClone()),
        };
        Assert.Empty(PersonenFunde(Lesen(Encoding.UTF8.GetBytes(gut.ToJsonString())).Aufgaben));
    }

    /// <summary>
    /// Weisung P12-526 (Anbindung spiel.json, vorher Nachspielen alter Spielstaende gleich): ein FIAE-Spielstand, der OHNE die
    /// FIAE-Aufgaben gespielt wurde (heute in der App: geloeste und falsch geloeste Tickets, verschobene Tickets, Feierabende ueber
    /// 30 Arbeitstage), ergibt nachgespielt MIT den Aufgaben genau denselben Stand (alle Felder wie vars(GameState)). Die Aufgaben
    /// kommen nur fuer die Zukunft dazu: Gegenprobe, am naechsten Arbeitstag sind FIAE-Tickets offen, ohne Abschnitt keines.
    /// </summary>
    /// <summary>
    /// Welle A 1.38.0 (Weisung P12-526): die Verwaltung mit dem Abschnitt des echten Pakets (wie die App ueber
    /// <c>Zustand.SpielAbschnitt</c>): ein neuer FIAE-Spielstand bekommt ab dem ersten Arbeitstag FIAE-Tickets, jedes offene Ticket
    /// steht im Spielinhalt der Verwaltung (die Tafel findet es). FISI bleibt genau der Inhalt der App. Gegenprobe ohne Abschnitt.
    /// </summary>
    [Fact]
    public void Verwaltung_MitEchtemAbschnitt_FiaeTicketsOffen_FisiGleich()
    {
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        using var ordner = new TempOrdner();
        var lernstand = new Lernstand(Path.Combine(ordner.Pfad, Lernstand.DateiName));
        var start = new DateTimeOffset(2026, 11, 30, 8, 0, 0, TimeSpan.Zero);
        var takt = 0;
        var schreiber = new LernstandSchreiber(lernstand, SpeichernTests.FesteUhr(() => start.AddSeconds(3 * ++takt)),
            LernstandSchreiber.NeueKennung, new Uhrabweichung(() => 1000.0, "start", "prozess"));
        int FiaeOffen(Func<string, FachrichtungsSpiel.Abschnitt?>? quelle)
        {
            var v = new Spielverwaltung(schreiber, "PC", SpielInhaltTests.Inhalt, () => Guid.NewGuid().ToString("N"), Vorgaenge.Sperren,
                fachrichtung: "ae", abschnitt: quelle);
            if (v.Lauf is null)
            {
                v.NeuerLauf(1);
                v.ZumSchreiben().Profil("Nico", new PyObjekt { { "haut", "hell" }, { "haare", "kurz" }, { "haarfarbe", "braun" }, { "kreis", "gelb" } },
                    Ereignisse.Normal);
            }
            var offen = v.Stand.OffeneTickets();
            Assert.All(offen, a => Assert.NotNull(SpielDaten.Auftrag(a["id"], v.SpielInhalt)));
            Assert.Same(SpielInhaltTests.Inhalt, new Spielverwaltung(schreiber, "PC", SpielInhaltTests.Inhalt, () => Guid.NewGuid().ToString("N"),
                Vorgaenge.Sperren, fachrichtung: Spielstaende.Fisi, abschnitt: quelle).SpielInhalt);
            return offen.Count(a => FachrichtungsSpiel.IstFachrichtungsKennung(a["id"]));
        }
        Assert.True(FiaeOffen(fr => fr == "ae" ? abschnitt : null) > 0);
        Assert.Equal(0, FiaeOffen(null));
    }

    [Fact]
    public void AlterFiaeSpielstand_NachgespieltMitAufgaben_GenauGleich()
    {
        var abschnitt = Lesen(File.ReadAllBytes(Quelle));
        var inhalt = SpielInhaltTests.Inhalt;
        var ohne = FachrichtungsSpiel.InhaltFuer(inhalt, "ae", null);
        var mit = FachrichtungsSpiel.InhaltFuer(inhalt, "ae", abschnitt);
        var zaehler = 0;
        var speicher = new SpielSpeicher(() => new DateTime(2026, 11, 1).AddSeconds(zaehler += 7)
            .ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture));
        var spiel = new Spielablauf(ohne, speicher);
        spiel.Profil("Nico", new PyObjekt { { "haut", "hell" }, { "haare", "kurz" }, { "haarfarbe", "braun" }, { "kreis", "gelb" } },
            Ereignisse.Normal);
        long geloest = 0, verschoben = 0;
        for (var tag = 0; tag < 30; tag++)
        {
            for (var schritt = 0; spiel.Stand.OffeneTickets() is { Count: > 0 } offen && schritt < 20; schritt++)
            {
                var auftrag = offen[0];
                var id = auftrag["id"];
                var falsch = (schritt + tag) % 3 == 0;
                object? antwort = Py.Str(auftrag["typ"]) switch
                {
                    "auswahl" => falsch ? "falsch geraten" : auftrag["antwort"],
                    "bestellung" => falsch ? new PyObjekt() : Bewertung.Warenkoerbe(auftrag, ohne)[0],
                    _ => null,
                };
                if (antwort is null)
                {
                    spiel.Verschieben(id);
                    verschoben++;
                }
                else
                {
                    spiel.Loesen(id, antwort, hilfe: false);
                    geloest++;
                }
            }
            spiel.SchlafenGehen();
        }
        Assert.True(geloest >= 10 && verschoben > 0, $"zu wenig gespielt: {geloest} geloest, {verschoben} verschoben");
        var ereignisse = speicher.Ereignisse();
        static string T(Spielstand s) => PythonJson.Text(PyAusgabe.Wert(s.Felder()));
        var alt = new Spielstand(ereignisse, ohne);
        var neu = new Spielstand(ereignisse, mit);
        Assert.Equal(T(alt), T(neu));
        Assert.Equal(SpielFingerabdruckTests.Hash(alt), SpielFingerabdruckTests.Hash(neu));
        Assert.DoesNotContain(alt.OffeneTickets(), a => FachrichtungsSpiel.IstFachrichtungsKennung(a["id"]));
        Assert.Contains(neu.OffeneTickets(), a => FachrichtungsSpiel.IstFachrichtungsKennung(a["id"]));
    }
}
