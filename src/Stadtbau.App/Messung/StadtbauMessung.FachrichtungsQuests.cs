using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using Avalonia.Controls;
using Avalonia.LogicalTree;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Pakete;
using Lernplattform.Core.Spiel;
using Lernplattform.Messung;
using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau.Messung;

/// <summary>
/// S 0.70.0 (Weisung P12-497, Nico P12-504, Entwurf E497): Quests der Fachrichtungs-Pakete im Reiter „Quests“. Das Werkzeug
/// laedt drei Probe-Pakete aus einer Ordner-Quelle (nie von GitHub) in seinen Datenordner: FIAE mit „Lücke füllen“ und
/// „Zeile markieren“, FIDP mit „Reihenfolge“, FIDV mit „Tabelle ausfüllen“. Geprueft: vorher keine Paket-Quest (Gegenprobe),
/// danach jede Quest jeder Fachrichtung in der Liste, unter dem Filter je Fachrichtung genau die Quests, die das Spiel fuer
/// sie hat (gleiche Reihenfolge), jede Form im Editor nur zum Lesen; Layout aller Groessen hell und dunkel mit Filter FIAE und
/// gewaehlter „Lücke füllen“ (wie Bild 2 des Entwurfs) und je Form an der ersten Groesse.
/// </summary>
public static partial class StadtbauMessung
{
    private static PyObjekt ProbeAufgabe(PyObjekt inhalt, string id, string titel, string typ, string felder)
    {
        var vorbild = SpielDaten.Liste(inhalt["aufgaben"]).Select(SpielDaten.Objekt)
            .First(x => Py.Str(SpielDaten.Get(x, "cat", "")) == Spielstaende.Gemeinsam && !Py.Hat(x, "vorlage") && !Py.Hat(x, "gruppe")
                && Py.Str(x["typ"]) == "auswahl");
        var q = (PyObjekt)Py.Kopie(vorbild)!;
        q.RemoveAll(e => e.Key is "optionen" or "antwort" or "nach");
        Py.Setzen(q, "id", id);
        Py.Setzen(q, "titel", titel);
        Py.Setzen(q, "typ", typ);
        foreach (var (k, v) in (PyObjekt)Py.Lesen(Encoding.UTF8.GetBytes(felder))!)
        {
            Py.Setzen(q, k, v);
        }
        return q;
    }

    private static byte[] ProbePaket(string fr, long stand, params PyObjekt[] aufgaben)
    {
        var listen = new JsonObject();
        foreach (var name in FachrichtungsPaket.Listen)
        {
            listen[name] = new JsonArray();
        }
        var dateien = new Dictionary<string, byte[]>(StringComparer.Ordinal)
        {
            [FachrichtungsPaket.LernenDatei] = Encoding.UTF8.GetBytes(new JsonObject { ["format"] = 1, ["fachrichtung"] = fr, ["listen"] = listen }.ToJsonString()),
            [FachrichtungsPaket.SaetzeDatei] = Encoding.UTF8.GetBytes(new JsonObject { ["format"] = 6, ["saetze"] = new JsonArray() }.ToJsonString()),
            [FachrichtungsSpiel.Datei] = Encoding.UTF8.GetBytes(PythonJson.Text(new PyObjekt
            {
                { "format", 1L }, { "fachrichtung", fr }, { "aufgaben", aufgaben.Cast<object?>().ToList() },
            })),
        };
        var angaben = new JsonObject();
        foreach (var (name, inhalt) in dateien.OrderBy(d => d.Key, StringComparer.Ordinal))
        {
            angaben[name] = new JsonObject { ["groesse"] = inhalt.LongLength, ["sha256"] = Convert.ToHexStringLower(SHA256.HashData(inhalt)) };
        }
        dateien[Paket.KopfDatei] = Encoding.UTF8.GetBytes(new JsonObject
        {
            ["format"] = 1, ["art"] = Paket.ArtLernen, ["kennung"] = FachrichtungsPaket.Kennung(fr), ["name"] = "Starttest " + fr,
            ["stand"] = stand, ["braucht_app"] = "A 1.0.0", ["text"] = "", ["dateien"] = angaben,
        }.ToJsonString());
        using var m = new MemoryStream();
        using (var zip = new ZipArchive(m, ZipArchiveMode.Create, true))
        {
            foreach (var (name, inhalt) in dateien)
            {
                using var s = zip.CreateEntry(name).Open();
                s.Write(inhalt);
            }
        }
        return m.ToArray();
    }

    private static async Task FachrichtungsQuestsAsync(Hauptansicht a, Window? f)
    {
        var p = a.Projekt!;
        var inhalt = p.Daten.Inhalt;
        a.QuestSeiteZeigen(Texte.Quests);
        await BildAsync(a);
        if (a.FrPaketeLaden is { } erstes)
        {
            await erstes;
        }
        // Gegenprobe: ohne Quelle keine Paket-Quest (der Start-Test laedt nie von GitHub)
        if (p.Quests().Any(q => q.Paket))
        {
            Fund("Fachrichtungs-Quests: ohne Testquelle schon Paket-Quests im Reiter");
        }
        var quelle = Path.Combine(Path.GetTempPath(), "stadtbau_frquelle_" + Environment.ProcessId.ToString(Inv));
        Directory.CreateDirectory(quelle);
        try
        {
            File.WriteAllBytes(Path.Combine(quelle, "lernen_ae_1.fipaket"), ProbePaket("ae", 1,
                ProbeAufgabe(inhalt, "ae:luecke", "Bruttopreis im Bestellmodul", Aufgabenformen.Luecke, """
                    {"code": ["decimal Brutto(decimal netto, decimal satz)", "{", "    if (netto [[1]] 0)", "        throw new ArgumentException();",
                              "    return netto * (1 + satz [[2]] 100);", "}"],
                     "luecken": [{"optionen": ["<", ">", "=="], "antwort": "<"}, {"optionen": ["*", "/", "-"], "antwort": "/"}]}
                    """),
                ProbeAufgabe(inhalt, "ae:markieren", "Fehlerhafte Zeile im Endpreis", Aufgabenformen.Markieren, """
                    {"zeilen": ["decimal Endpreis(decimal preis, bool treu)", "{", "    var rabatt = treu ? 0.1m : 0m;", "    var netto = preis;",
                                "    netto = netto - preis * rabatt;", "    var steuer = netto * 0.19m;", "    netto = netto - preis * rabatt;", "    return netto + steuer;"],
                     "falsch": [7, 5]}
                    """)));
            File.WriteAllBytes(Path.Combine(quelle, "lernen_dpa_1.fipaket"), ProbePaket("dpa", 1,
                ProbeAufgabe(inhalt, "dpa:reihe", "Ablauf einer Datenstrecke", Aufgabenformen.Reihenfolge, """
                    {"schritte": ["Rohdaten abholen", "Daten pruefen", "Daten umwandeln", "In das Lager laden", "Bericht erzeugen"]}
                    """)));
            File.WriteAllBytes(Path.Combine(quelle, "lernen_dv_1.fipaket"), ProbePaket("dv", 1,
                ProbeAufgabe(inhalt, "dv:tabelle", "Alarm am Lagertor", Aufgabenformen.Tabelle, """
                    {"spalten": ["Tor offen", "Scharf", "Alarm"], "optionen": ["0", "1"],
                     "zeilen": [["0", "0", {"soll": "0"}], ["1", "0", {"soll": "0"}], ["0", "1", {"soll": "0"}], ["1", "1", {"soll": "1"}]]}
                    """)));
            Environment.SetEnvironmentVariable(PaketQuelle.Umgebung, quelle);
            a.FrPaketeNeuFuerTests();
            await a.FrPaketeLaden!;
            await BildAsync(a);
            var paket = p.Quests().Where(q => q.Paket).Select(q => q.Id).ToList();
            if (!paket.SequenceEqual(["ae:luecke", "ae:markieren", "dpa:reihe", "dv:tabelle"]) || a.QuestListeIds.Count != p.Quests().Count)
            {
                Fund("Fachrichtungs-Quests: geladen " + string.Join(",", paket) + ", Liste " + a.QuestListeIds.Count.ToString(Inv)
                    + " statt " + p.Quests().Count.ToString(Inv));
            }
            // je Fachrichtung: genau die Quests des Spiels (Werkzeug = Spiel)
            foreach (var fr in FachrichtungsQuests.Filter)
            {
                a.QuestFilterFachrichtung(fr);
                await BildAsync(a);
                var abschnitt = p.PaketQuests.FirstOrDefault(x => x.Fachrichtung == fr);
                var spiel = SpielDaten.Liste(FachrichtungsSpiel.InhaltFuer(inhalt, fr, abschnitt)["aufgaben"]).Select(SpielDaten.Objekt)
                    .Where(x => !Py.Hat(x, "vorlage")).Select(x => Py.Str(x["id"])).ToList();
                // die Liste zeigt neue Quests zuerst, dann Paket-Quests, eigene, gemeinsame (Entwurf E497); je Gruppe wie das Spiel
                var quests = p.Quests().ToDictionary(q => q.Id);
                var liste = a.QuestListeIds.Where(id => quests[id].Bestand).ToList();
                string Gruppe(string id) => !quests.TryGetValue(id, out var q) ? "?" : q.Paket ? "paket"
                    : q.Fachrichtung == QuestDaten.AlleFachrichtungen && !q.Umgehaengt ? "gemeinsam" : "eigen";
                var reihe = new[] { "paket", "eigen", "gemeinsam" };
                if (liste.Count != spiel.Count || !liste.Select(Gruppe).SequenceEqual(liste.Select(Gruppe).OrderBy(g => Array.IndexOf(reihe, g)))
                    || reihe.Any(g => !liste.Where(id => Gruppe(id) == g).SequenceEqual(spiel.Where(id => Gruppe(id) == g))))
                {
                    Fund("Fachrichtungs-Quests: Filter " + fr + " zeigt " + liste.Count.ToString(Inv) + " Quests, das Spiel hat " + spiel.Count.ToString(Inv));
                }
            }
            a.QuestFilterFachrichtung("ae");
            a.QuestOeffnen("ae:luecke");
            await BildAsync(a);
            if (!a.QuestEditor.GetLogicalDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("[1] 0)", StringComparison.Ordinal) == true)
                || a.QuestEditor.GetLogicalDescendants().OfType<TextBox>().Any())
            {
                Fund("Fachrichtungs-Quests: Editor zeigt den Code der Lücke nicht oder hat Eingabefelder (nur lesen)");
            }
            await AlleGroessenAsync(a, f, "Quests Fachrichtung FIAE Luecke");
            foreach (var (fr, id) in new[] { ("ae", "ae:markieren"), ("dpa", "dpa:reihe"), ("dv", "dv:tabelle") })
            {
                a.QuestFilterFachrichtung(fr);
                a.QuestOeffnen(id);
                await GroesseAsync(a, f, Groessen[0].B, Groessen[0].H);
                Layout(a, "Quests Fachrichtung " + id);
                BeschriftungPruefen(a, "Quests Fachrichtung " + id);
            }
            Messwerte.Notiere("Fachrichtungs-Quests: " + paket.Count.ToString(Inv) + " Paket-Quests geladen und geprueft");
        }
        finally
        {
            Environment.SetEnvironmentVariable(PaketQuelle.Umgebung, null);
            a.FrPaketeLeerenFuerTests();
            a.QuestOeffnen(null);
            try
            {
                Directory.Delete(quelle, true);
            }
            catch (IOException)
            {
                // bleibt im Temp-Ordner liegen
            }
        }
    }
}
