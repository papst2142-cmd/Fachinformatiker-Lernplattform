using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;

namespace Lernplattform.Tests;

/// <summary>
/// Weisung P12-498 Punkt 2 (Unterbau Werkzeug-Quests, P12-497): der gemeinsame Leser des Abschnitts <c>spiel</c> der
/// Fachrichtungs-Pakete (<see cref="FachrichtungsSpiel"/>). Abnahmesaetze: (1) ein guter Abschnitt wird gelesen und genauso
/// aufbereitet wie <c>inhalte/spiel/</c>; (2) jeder Aufbaufehler gibt einen Grund, nie eine Ausnahme; (3) dieselben Regeln wie
/// die Ladepruefung des Spiels; (4) ein Spielstand der Fachrichtung spielt die Aufgaben, FISI bleibt genau gleich; (5) die
/// Aufgaben einer Fachrichtung sind keine Paket-Quests (sie zaehlen zu den Tickets des Tages). Jede Pruefung mit Gegenprobe.
/// </summary>
public class FachrichtungsSpielTests
{
    private static PyObjekt Inhalt => SpielInhaltTests.Inhalt;

    /// <summary>Eine echte gemeinsame Wirtschafts-Aufgabe als Muster, umgeschrieben auf die Fachrichtung (Kennung und Ticket).</summary>
    internal static PyObjekt Muster(string fr, string name)
    {
        var vorbild = SpielDaten.Liste(Inhalt["aufgaben"]).Select(SpielDaten.Objekt)
            .First(a => Py.Str(SpielDaten.Get(a, "cat", "")) == Spielstaende.Gemeinsam && !Py.Hat(a, "vorlage") && !Py.Hat(a, "gruppe"));
        var neu = (PyObjekt)Py.Kopie(vorbild)!;
        Py.Setzen(neu, "id", fr + ":" + name);
        Py.Setzen(neu, "ticket", new List<object?> { "Probeauftrag " + name + " der Fachrichtung " + fr + "." });
        return neu;
    }

    internal static byte[] Json(string fr, params PyObjekt[] aufgaben) =>
        Encoding.UTF8.GetBytes(PythonJson.Text(new PyObjekt
        {
            { "format", 1L }, { "fachrichtung", fr }, { "aufgaben", aufgaben.Cast<object?>().ToList() },
        }));

    private static List<string> Gruende(byte[] daten, string fr = "ae")
    {
        var (wert, gruende) = FachrichtungsSpiel.Lesen(daten, fr);
        Assert.True(wert is null == gruende.Count > 0);
        return gruende;
    }

    [Fact]
    public void Lesen_GuterAbschnitt_WieInhalteSpielAufbereitet()
    {
        var (wert, gruende) = FachrichtungsSpiel.Lesen(Json("ae", Muster("ae", "eins"), Muster("ae", "zwei")), "ae");
        Assert.Empty(gruende);
        Assert.NotNull(wert);
        Assert.Equal(["ae:eins", "ae:zwei"], wert.Aufgaben.Select(a => Py.Str(a["id"])));
        // Zeilenlisten werden zu Texten wie beim Laden des Spiels (SpielInhalt.Auftraege)
        Assert.IsType<string>(wert.Aufgaben[0]["ticket"]);
        Assert.Empty(wert.Zwischenfaelle);
    }

    [Fact]
    public void Lesen_JederAufbaufehler_EinGrund_NieAusnahme()
    {
        Assert.Equal(["spiel.json: kein gültiges JSON"], Gruende("{kaputt"u8.ToArray()));
        Assert.Equal(["spiel.json: kein Objekt"], Gruende("[]"u8.ToArray()));
        Assert.Equal(["spiel.json: Format 2 ist neuer als diese App (kann 1)"], Gruende("""{"format": 2, "fachrichtung": "ae"}"""u8.ToArray()));
        Assert.Equal(["spiel.json: Feld „format“ fehlt oder ist falsch"], Gruende("""{"fachrichtung": "ae"}"""u8.ToArray()));
        Assert.Equal(["spiel.json: Feld „fachrichtung“ ist nicht „ae“"], Gruende(Json("dv", Muster("dv", "x"))));
        Assert.Equal(["spiel.json: Fachrichtung „si“ hat keinen eigenen Abschnitt"], Gruende(Json("si"), "si"));
        Assert.Equal(["spiel.json: unbekanntes Feld „story“"], Gruende("""{"format": 1, "fachrichtung": "ae", "story": {}}"""u8.ToArray()));
        Assert.Equal(["spiel.json: „aufgaben“ ist keine Liste"], Gruende("""{"format": 1, "fachrichtung": "ae", "aufgaben": {}}"""u8.ToArray()));
        var ohneVorsatz = Muster("ae", "x");
        Py.Setzen(ohneVorsatz, "id", "x");
        Assert.Equal(["spiel.json: Eintrag Nr. 1 (x): Kennung beginnt nicht mit „ae:“"], Gruende(Json("ae", ohneVorsatz)));
        var fremd = Muster("dv", "x");
        Assert.Equal(["spiel.json: Eintrag Nr. 1 (dv:x): Kennung beginnt nicht mit „ae:“"], Gruende(Json("ae", fremd)));
        Assert.StartsWith("spiel.json: Eintrag nicht lesbar", Gruende("""{"format": 1, "fachrichtung": "ae", "aufgaben": [1]}"""u8.ToArray()).Single(),
            StringComparison.Ordinal);
    }

    [Fact]
    public void Pruefen_DieselbenRegelnWieDieLadepruefung_MitGegenprobe()
    {
        var (gut, _) = FachrichtungsSpiel.Lesen(Json("ae", Muster("ae", "eins")), "ae");
        Assert.NotNull(gut);
        Assert.Empty(FachrichtungsSpiel.Pruefen(Inhalt, gut, SpielPruefungTests.Lernen));
        // Gegenprobe: unbekannter Typ und derselbe Tickettext wie eine Aufgabe des Bestands werden gefunden
        var kaputt = Muster("ae", "zwei");
        Py.Setzen(kaputt, "typ", "gibtsnicht");
        var (schlecht, _) = FachrichtungsSpiel.Lesen(Json("ae", kaputt), "ae");
        Assert.NotNull(schlecht);
        var funde = FachrichtungsSpiel.Pruefen(Inhalt, schlecht, SpielPruefungTests.Lernen);
        Assert.Contains(funde, f => f.Contains("ae:zwei", StringComparison.Ordinal) && f.Contains("unbekannter Typ", StringComparison.Ordinal));
    }

    [Fact]
    public void InhaltFuer_Fachrichtung_MitAbschnitt_FisiGleich()
    {
        var (abschnitt, _) = FachrichtungsSpiel.Lesen(Json("ae", Muster("ae", "eins")), "ae");
        Assert.NotNull(abschnitt);
        var ae = FachrichtungsSpiel.InhaltFuer(Inhalt, "ae", abschnitt);
        var ohne = Spielstaende.InhaltFuer(Inhalt, "ae");
        Assert.Equal(SpielDaten.Liste(ohne["aufgaben"]).Count + 1, SpielDaten.Liste(ae["aufgaben"]).Count);
        Assert.Contains(SpielDaten.Liste(ae["aufgaben"]), a => Py.Str(SpielDaten.Objekt(a)["id"]) == "ae:eins");
        // FISI und eine andere Fachrichtung: genau wie ohne Abschnitt
        Assert.Same(Inhalt, FachrichtungsSpiel.InhaltFuer(Inhalt, Spielstaende.Fisi, abschnitt));
        Assert.Equal(PythonJson.Text(Spielstaende.InhaltFuer(Inhalt, "dv")), PythonJson.Text(FachrichtungsSpiel.InhaltFuer(Inhalt, "dv", abschnitt)));
    }

    [Fact]
    public void AufgabeEinerFachrichtung_IstKeinePaketQuest_MitGegenprobe()
    {
        foreach (var fr in FachrichtungsSpiel.Fachrichtungen)
        {
            Assert.True(FachrichtungsSpiel.IstFachrichtungsKennung(fr + ":x"));
            Assert.False(PaketQuests.IstPaketAufgabe(fr + ":x"));
            Assert.False(PaketQuests.NichtImTag(fr + ":x"));
        }
        // Gegenprobe: eine Quest einer Paket-Stadt bleibt eine Paket-Quest, eine Kennung ohne Vorsatz nicht
        Assert.True(PaketQuests.IstPaketAufgabe("talheimsued:q1"));
        Assert.True(PaketQuests.NichtImTag("talheimsued:q1"));
        Assert.False(FachrichtungsSpiel.IstFachrichtungsKennung("talheimsued:q1"));
        Assert.False(FachrichtungsSpiel.IstFachrichtungsKennung("aex:q1"));
        Assert.False(PaketQuests.IstPaketAufgabe("angebot-notebooks"));
    }
}
