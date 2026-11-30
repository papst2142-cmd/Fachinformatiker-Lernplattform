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
}
