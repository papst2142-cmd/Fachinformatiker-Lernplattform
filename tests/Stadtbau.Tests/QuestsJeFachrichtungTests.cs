using System.Text;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// Welle A 1.31.0 (Sammelliste 485, Weisung P12-497, Nico 30.11.2026: Werkzeug und Spiel immer gleich): die Quests, die das
/// Spiel je Fachrichtung kennt, stehen auch im Werkzeug unter „Quests“. In W1 spielen FIAE, FIDP und FIDV nur die gemeinsamen
/// Wirtschafts-Quests aus demselben Spielinhalt; das Werkzeug zeigt sie heute schon (als FISI-Bestand). Mit den Quests aus den
/// Fachrichtungs-Paketen (W2) wird dieser Vergleich auf Gleichheit je Fachrichtung erweitert.
/// </summary>
public class QuestsJeFachrichtungTests
{
    private static PyObjekt Inhalt => Daten.Spiel.Inhalt;

    /// <summary>Die Quests (ohne wiederkehrende Auftraege), die ein Spielstand dieser Fachrichtung spielt.</summary>
    private static List<string> SpielQuests(string fr) =>
        [.. SpielDaten.Liste(Spielstaende.InhaltFuer(Inhalt, fr)["aufgaben"]).Select(SpielDaten.Objekt)
            .Where(a => !Py.Hat(a, "vorlage")).Select(a => Py.Str(a["id"]))];

    private static List<string> WerkzeugQuests() => [.. QuestDaten.BestandQuests(Inhalt).Select(a => Py.Str(a["id"]))];

    [Fact]
    public void Fisi_SpielUndWerkzeugGleich()
    {
        var werkzeug = WerkzeugQuests();
        Assert.NotEmpty(werkzeug);
        Assert.Equal(werkzeug, SpielQuests(Spielstaende.Fisi));
    }

    [Theory]
    [InlineData("ae")]
    [InlineData("dpa")]
    [InlineData("dv")]
    public void AndereFachrichtungen_JedeQuestDesSpielsStehtImWerkzeug(string fr)
    {
        var spiel = SpielQuests(fr);
        var werkzeug = WerkzeugQuests().ToHashSet(StringComparer.Ordinal);
        Assert.NotEmpty(spiel);
        Assert.All(spiel, id => Assert.Contains(id, werkzeug));
        // nur gemeinsame Wirtschafts-Quests (Gegenprobe: FISI hat auch andere Themen, die hier fehlen muessen)
        var cat = QuestDaten.BestandQuests(Inhalt).ToDictionary(a => Py.Str(a["id"]), a => Py.Str(SpielDaten.Get(a, "cat", "")));
        Assert.All(spiel, id => Assert.Equal(Spielstaende.Gemeinsam, cat[id]));
        Assert.Contains(SpielQuests(Spielstaende.Fisi), id => cat[id] != Spielstaende.Gemeinsam);
    }
    /// <summary>
    /// Weisung P12-498 Punkt 2 (Unterbau): mit einem Abschnitt <c>spiel</c> im Fachrichtungs-Paket liest das Werkzeug dieselben
    /// Quests wie das Spiel, ueber denselben Leser (<see cref="FachrichtungsSpiel"/>): Spiel = Werkzeug je Fachrichtung, in derselben
    /// Reihenfolge. Gegenprobe: ohne Abschnitt fehlt die Paket-Quest auf beiden Seiten.
    /// </summary>
    [Theory]
    [InlineData("ae")]
    [InlineData("dpa")]
    [InlineData("dv")]
    public void MitAbschnitt_SpielGleichWerkzeug(string fr)
    {
        var vorbild = SpielDaten.Liste(Inhalt["aufgaben"]).Select(SpielDaten.Objekt)
            .First(a => Py.Str(SpielDaten.Get(a, "cat", "")) == Spielstaende.Gemeinsam && !Py.Hat(a, "vorlage") && !Py.Hat(a, "gruppe"));
        var quest = (PyObjekt)Py.Kopie(vorbild)!;
        Py.Setzen(quest, "id", fr + ":probe");
        Py.Setzen(quest, "ticket", new List<object?> { "Probe der Fachrichtung " + fr + "." });
        var json = Encoding.UTF8.GetBytes(PythonJson.Text(new PyObjekt
        {
            { "format", 1L }, { "fachrichtung", fr }, { "aufgaben", new List<object?> { quest } },
        }));
        var (abschnitt, gruende) = FachrichtungsSpiel.Lesen(json, fr);
        Assert.Empty(gruende);
        var inhalt = FachrichtungsSpiel.InhaltFuer(Inhalt, fr, abschnitt);
        var spiel = SpielDaten.Liste(inhalt["aufgaben"]).Select(SpielDaten.Objekt).Where(a => !Py.Hat(a, "vorlage"))
            .Select(a => Py.Str(a["id"])).ToList();
        var werkzeug = QuestDaten.BestandQuests(inhalt).Select(a => Py.Str(a["id"])).ToList();
        Assert.Equal(spiel, werkzeug);
        Assert.Contains(fr + ":probe", werkzeug);
        Assert.DoesNotContain(fr + ":probe", QuestDaten.BestandQuests(Spielstaende.InhaltFuer(Inhalt, fr)).Select(a => Py.Str(a["id"])));
    }
}
