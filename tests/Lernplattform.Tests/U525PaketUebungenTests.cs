using System.IO.Compression;
using System.Text;
using System.Text.Json.Nodes;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Pruefung.Echt;

namespace Lernplattform.Tests;

/// <summary>
/// U525 Bau (Plan U525-11 Schritte 1 und 2): die Uebungsaufgaben 2026 von FIAE, FIDP, FIDV und FISI liegen im Fachrichtungs-Paket
/// (<c>uebungen_2026.json</c>), nur AP1 bleibt im Programm. Abnahmesaetze: (1) das Paket prueft die Datei ganz (Aufbau, Teil passt zur
/// Fachrichtung, Ladepruefung, Kennungen einmalig), jeder Fehler macht das Paket ungueltig, nie still weg; ohne die Datei bleibt das
/// Paket wie heute; (2) die App laedt diese Teile nur aus den geladenen Paketen (Gegenprobe: eingebaute Datei wird nicht genommen),
/// AP1 aus der App; das Programm bettet die acht Teil-Dateien nicht mehr ein. Nur Testdaten (A3).
/// </summary>
public sealed class U525PaketUebungenTests
{
    private static readonly string Echt = Path.Combine(Pfade.Wurzel, "tests/Lernplattform.Tests/Testdaten/pakete_echt");

    /// <summary>Probe-Teil dv_b1 (eine Aufgabe dv_b1_u701) als Inhalt von uebungen_2026.json.</summary>
    private static JsonObject Uebungen(string fr = "dv", string teil = "dv_b1", byte[]? datei = null) => new()
    {
        ["format"] = 1,
        ["fachrichtung"] = fr,
        ["teile"] = new JsonObject { [teil] = JsonNode.Parse(datei ?? Uebung2026.ProbeDatei()) },
    };

    private static byte[] Bytes(JsonNode n) => Encoding.UTF8.GetBytes(n.ToJsonString());

    private static Dictionary<string, byte[]> EchtesPaket(string fr, long stand)
    {
        var dateien = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        using var zip = ZipFile.OpenRead(Path.Combine(Echt, $"lernen_{fr}_{stand}.fipaket"));
        foreach (var e in zip.Entries)
        {
            using var s = e.Open();
            using var m = new MemoryStream();
            s.CopyTo(m);
            dateien[e.FullName] = m.ToArray();
        }
        return dateien;
    }

    [Fact]
    public void S1_PaketLesen_Gut_UndJederFehlerKlar()
    {
        var (teile, grund) = Uebung2026.PaketLesen(Bytes(Uebungen()), "dv");
        Assert.Null(grund);
        Assert.Equal(["dv_b1"], teile.Keys);
        Assert.Equal(["dv_b1_u701"], Uebung2026.Laden(teile["dv_b1"], "dv_b1").Aufgaben.Select(a => a.Kennung));

        // Gegenproben: jeder Fehler hat einen Grund und liefert keine Teile
        var falsch = new List<(string Name, byte[] Datei, string Fachrichtung)>
        {
            ("JSON", "{"u8.ToArray(), "dv"),
            ("format", Bytes(new JsonObject { ["format"] = 2, ["fachrichtung"] = "dv", ["teile"] = Uebungen()["teile"]!.DeepClone() }), "dv"),
            ("fachrichtung", Bytes(Uebungen()), "ae"),
            ("teile", Bytes(new JsonObject { ["format"] = 1, ["fachrichtung"] = "dv", ["teile"] = new JsonObject() }), "dv"),
            ("teile.dv_b3", Bytes(Uebungen(teil: "dv_b3")), "dv"),
            ("teile.ap1", Bytes(Uebungen(teil: "ap1")), "dv"),
        };
        // Aufgabe mit Ladefehler (Punkte fehlen)
        var kaputt = JsonNode.Parse(Uebung2026.ProbeDatei())!;
        kaputt["aufgaben"]![0]!.AsObject().Remove("kennung");
        falsch.Add(("Ladefehler", Bytes(Uebungen(datei: Bytes(kaputt))), "dv"));
        // Teil ohne Aufgabe
        falsch.Add(("leer", Bytes(Uebungen(datei: """{"format": 7, "aufgaben": []}"""u8.ToArray())), "dv"));
        // dieselbe Aufgabe in b2 (Kennung passt nicht zum Teil oder doppelt: beides ein Fehler)
        var zwei = Uebungen();
        zwei["teile"]!["dv_b2"] = JsonNode.Parse(Uebung2026.ProbeDatei());
        falsch.Add(("doppelt", Bytes(zwei), "dv"));
        foreach (var (name, datei, fr) in falsch)
        {
            var (t, g) = Uebung2026.PaketLesen(datei, fr);
            Assert.True(g is { Length: > 0 }, name);
            Assert.Empty(t);
        }
    }

    [Fact]
    public void S1_EchtesPaket_MitUndOhneUebungen_FehlerMachtPaketUngueltig()
    {
        // ohne die Datei: wie heute, keine Uebungen
        var ohne = EchtesPaket("dv", 5);
        var (inhaltOhne, grundOhne, _) = FachrichtungsPaket.LesenOffen(ohne, "dv", 5, false);
        Assert.Null(grundOhne);
        Assert.Empty(inhaltOhne!.Uebungen);

        var mit = new Dictionary<string, byte[]>(ohne) { [Uebung2026.PaketDatei] = Bytes(Uebungen()) };
        var (inhalt, grund, _) = FachrichtungsPaket.LesenOffen(mit, "dv", 5, false);
        Assert.Null(grund);
        Assert.Equal(["dv_b1"], inhalt!.Uebungen.Keys);

        // Gegenprobe: ein Fehler in der Datei macht das ganze Paket ungueltig, mit Dateiname im Grund
        var kaputt = new Dictionary<string, byte[]>(ohne) { [Uebung2026.PaketDatei] = Bytes(Uebungen(fr: "ae")) };
        var (keins, fehler, _) = FachrichtungsPaket.LesenOffen(kaputt, "dv", 5, false);
        Assert.Null(keins);
        Assert.Contains(Uebung2026.PaketDatei, fehler);
    }

    /// <summary>
    /// Weisung L-80/L-82 G3: spiel.json und uebungen_2026.json werden gleichzeitig gelesen; die Reihenfolge der Gruende bleibt
    /// (erst spiel.json, dann uebungen_2026.json). Gegenprobe: nur uebungen_2026.json kaputt nennt diese Datei.
    /// </summary>
    [Fact]
    public void G3_GleichzeitigGelesen_ReihenfolgeDerGruendeBleibt()
    {
        var ohne = EchtesPaket("dv", 5);
        var beide = new Dictionary<string, byte[]>(ohne)
        {
            [Lernplattform.Core.Spiel.FachrichtungsSpiel.Datei] = Encoding.UTF8.GetBytes("{"),
            [Uebung2026.PaketDatei] = Bytes(Uebungen(fr: "ae")),
        };
        for (var i = 0; i < 20; i++)
        {
            var (keins, grund, _) = FachrichtungsPaket.LesenOffen(beide, "dv", 5, false);
            Assert.Null(keins);
            Assert.Contains(Lernplattform.Core.Spiel.FachrichtungsSpiel.Datei, grund);
            Assert.DoesNotContain(Uebung2026.PaketDatei, grund);
        }
        var nurUebungen = new Dictionary<string, byte[]>(ohne) { [Uebung2026.PaketDatei] = Bytes(Uebungen(fr: "ae")) };
        var (_, g2, _) = FachrichtungsPaket.LesenOffen(nurUebungen, "dv", 5, false);
        Assert.Contains(Uebung2026.PaketDatei, g2);
    }

    /// <summary>Merker wie <see cref="PaketAblage"/> (nur im Speicher).</summary>
    private sealed class Merker : IPaketPruefMerker
    {
        public HashSet<string> Schluessel { get; } = new(StringComparer.Ordinal);

        public bool Bekannt(string schluessel) => Schluessel.Contains(schluessel);

        public void Merken(string schluessel) => Schluessel.Add(schluessel);
    }

    /// <summary>Echtes Paket mit anderem <c>uebungen_2026.json</c>; Groesse und Pruefsumme im Kopf passend neu.</summary>
    private static Dictionary<string, byte[]> MitUebungen(Dictionary<string, byte[]> paket, byte[] uebungen)
    {
        var dateien = new Dictionary<string, byte[]>(paket, StringComparer.Ordinal) { [Uebung2026.PaketDatei] = uebungen };
        var kopf = JsonNode.Parse(paket[Paket.KopfDatei])!.AsObject();
        kopf["dateien"]![Uebung2026.PaketDatei] = new JsonObject
        {
            ["groesse"] = uebungen.LongLength,
            ["sha256"] = Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(uebungen)),
        };
        dateien[Paket.KopfDatei] = Bytes(kopf);
        return dateien;
    }

    /// <summary>
    /// U525 Schritt 7 (Start-Test „Inhalte laden AE“ 615-701 ms statt hoechstens 400 ms; 460 ms davon die Ladepruefung der 350
    /// Übungsaufgaben im Paket bei jedem Programmstart): ein Paket, das mit dieser App schon ganz gut war (Merker), laesst wie bei den
    /// Saetzen (Lauf 1193) auch die Ladepruefung der Übungsaufgaben aus. Der Schluessel des Merkers nennt dafuer auch die Pruefsumme von
    /// uebungen_2026.json. Gegenprobe: ein Paket mit gleichen lernen.json und Saetzen, aber einer Übungsaufgabe mit Ladefehler, ist nicht
    /// bekannt und bleibt rot (mit dem alten Schluessel waere es als bekannt durchgegangen); ohne Merker bleibt jede Pruefung ganz.
    /// </summary>
    [Fact]
    public void S3_BekanntesPaket_OhneLadepruefungDerUebungen_SchluesselMitUebungen_KaputtesBleibtRot()
    {
        var kaputtDatei = JsonNode.Parse(Uebung2026.ProbeDatei())!;
        kaputtDatei["aufgaben"]![0]!.AsObject().Remove("kennung");
        var kaputt = Bytes(Uebungen(datei: Bytes(kaputtDatei)));
        // nur der Aufbau ohne „ganz“, mit „ganz“ der Ladefehler
        Assert.Null(Uebung2026.PaketLesen(kaputt, "dv", ganz: false).Grund);
        Assert.Equal(["dv_b1"], Uebung2026.PaketLesen(kaputt, "dv", ganz: false).Teile.Keys);
        Assert.NotNull(Uebung2026.PaketLesen(kaputt, "dv", ganz: true).Grund);
        Assert.NotNull(Uebung2026.PaketLesen(kaputt, "dv").Grund);

        var echt = EchtesPaket("dv", 6);
        var merker = new Merker();
        var gut = Paket.Pruefen(echt, "A 1.59.0", null, false, merker);
        Assert.Null(gut.Grund);
        var schluessel = Assert.Single(merker.Schluessel);
        Assert.EndsWith(":" + Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(echt[Uebung2026.PaketDatei])), schluessel);
        // bekannt: gleiches Ergebnis (Inhalt mit allen Teilen), nichts neu gemerkt
        var wieder = Paket.Pruefen(echt, "A 1.59.0", null, true, merker);
        Assert.Null(wieder.Grund);
        Assert.Equal(["dv_b1", "dv_b2"], wieder.Lernen!.Uebungen.Keys.Order());
        Assert.Single(merker.Schluessel);
        // Gegenprobe: andere Übungsaufgaben mit Ladefehler, gleiche lernen.json und Saetze -> nicht bekannt, rot, nicht gemerkt
        var rot = Paket.Pruefen(MitUebungen(echt, kaputt), "A 1.59.0", null, true, merker);
        Assert.Contains(Uebung2026.PaketDatei, rot.Grund);
        Assert.Single(merker.Schluessel);
        Assert.Contains(Uebung2026.PaketDatei, Paket.Pruefen(MitUebungen(echt, kaputt), "A 1.59.0", null, false, null).Grund);
    }

    [Fact]
    public void S2_App_LaedtPaketTeileNurAusDemPaket_Ap1AusDerApp()
    {
        var mit = new Dictionary<string, byte[]>(EchtesPaket("dv", 5)) { [Uebung2026.PaketDatei] = Bytes(Uebungen()) };
        var inhalt = FachrichtungsPaket.LesenOffen(mit, "dv", 5, false).Inhalt!;
        // "eingebaut" liefert fuer jede Datei die Probe: nur AP1 darf daraus kommen
        byte[]? Eingebaut(string name) => name == Uebung2026.DateiName(Uebung2026.Ap1Teil) ? Uebung2026.ProbeDatei(true)
            : Uebung2026.ProbeDatei();
        var pakete = new Dictionary<string, FachrichtungsInhalt>(StringComparer.Ordinal) { ["dv"] = inhalt };
        var bestand = Uebung2026.LadenAlle(Eingebaut, pakete);
        Assert.Empty(bestand.Fehler);
        Assert.Equal(["dv_b1"], bestand.Aufgaben.Where(a => a.Bereich != Uebung2026.Ap1Teil).Select(Uebung2026.TeilVon).Distinct());
        Assert.Contains(bestand.Aufgaben, a => a.Bereich == Uebung2026.Ap1Teil);
        // Gegenprobe: ohne Paket keine dv-Aufgabe, obwohl "eingebaut" sie haette
        var ohne = Uebung2026.LadenAlle(Eingebaut, new Dictionary<string, FachrichtungsInhalt>(StringComparer.Ordinal));
        Assert.Empty(ohne.Fehler);
        Assert.DoesNotContain(ohne.Aufgaben, a => a.Bereich != Uebung2026.Ap1Teil);
        Assert.Contains(ohne.Aufgaben, a => a.Bereich == Uebung2026.Ap1Teil);
        Assert.Equal("dv", Uebung2026.PaketFachrichtung("dv_b1"));
        Assert.Null(Uebung2026.PaketFachrichtung(Uebung2026.Ap1Teil));
    }

    /// <summary>Das Programm bettet genau die acht Teil-Dateien der Pakete nicht ein (Muster im Projekt), AP1 bleibt (Gegenprobe).</summary>
    [Fact]
    public void S2_Programm_OhneTeilDateienDerPakete_Ap1Bleibt()
    {
        var projekt = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Lernplattform.App.csproj"));
        const string muster = @"..\..\inhalte_csharp\lernen\uebungsaufgaben_2026_*_b?.json";
        var zeilen = projekt.Split('\n').Select(z => z.Trim()).ToList();
        var lernen = zeilen.FindIndex(z => z.Contains(@"Include=""..\..\inhalte_csharp\lernen\*.json""", StringComparison.Ordinal));
        var weg = zeilen.FindIndex(z => z == @"<EmbeddedResource Remove=""" + muster + @""" />");
        Assert.True(lernen >= 0 && weg > lernen, "Remove nach dem Einbetten");
        // das Muster trifft genau die Teil-Dateien der vier Fachrichtungen, nicht AP1
        var regel = new System.Text.RegularExpressions.Regex("^uebungsaufgaben_2026_.*_b.\\.json$");
        var dateien = Directory.GetFiles(Path.Combine(Pfade.Wurzel, "inhalte_csharp", "lernen"), "uebungsaufgaben_2026_*.json")
            .Select(Path.GetFileName).ToList();
        var paketTeile = new[] { "si", "ae", "dpa", "dv" }.SelectMany(Uebung2026.PaketTeile).Select(t => Uebung2026.DateiName(t) + ".json").Order();
        Assert.Equal(paketTeile, dateien.Where(d => regel.IsMatch(d!)).Order());
        Assert.DoesNotMatch(regel, Uebung2026.DateiName(Uebung2026.Ap1Teil) + ".json");
        Assert.Equal(Uebung2026.Teile.Where(t => t != Uebung2026.Ap1Teil).Order(), new[] { "si", "ae", "dpa", "dv" }.SelectMany(Uebung2026.PaketTeile).Order());
    }
}
