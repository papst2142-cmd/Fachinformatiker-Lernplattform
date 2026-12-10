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
