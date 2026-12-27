using System.Globalization;
using System.Text.Json;
using Lernplattform.GodotTeil;
using Lernplattform.GodotTeil.Arkade.Wacht;

namespace Lernplattform.Tests;

/// <summary>
/// Weisungen ARK-81 L1 und ARK-39: der <see cref="WachtDurchspieler"/> spielt mit mehreren Startzahlen alle 30 Dungeons samt Bossen durch. Kommt er
/// irgendwo nicht weiter, ist der Test rot und zeigt den Raum. Seine Zeiten sind die belegten Bestwerte der Bestenliste
/// (<c>daten/wacht_bestwerte.json</c>); neu schreiben mit <c>LERNPLATTFORM_WACHT_BESTWERTE=datei</c>.
/// </summary>
public sealed class ArkadeWachtDurchlaufTests
{
    private const int Laeufe = 8;

    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    [Fact]
    public void AlleDungeons_SindDurchspielbar_UndBelegenDieBestwerte()
    {
        var (zahlen, bausteine) = (WachtZahlen.Lesen(Datei("wacht_zahlen.json")), WachtBausteine.Lesen(Datei("wacht_bausteine.json")));
        var (zeiten, fehler) = (new double[Laeufe, 30], new string[Laeufe]);
        Parallel.For(0, Laeufe, new ParallelOptions { MaxDegreeOfParallelism = 4 }, l =>
        {
            var s = new WachtDurchspieler(zahlen, bausteine, l + 1);
            for (var i = 0; i < 30; i++)
            {
                if (s.Dungeon(i / 10, (i % 10) + 1) is not { } t) { fehler[l] = $"Startzahl {l + 1}: {s.Woran}"; return; }
                zeiten[l, i] = t;
            }
        });
        Assert.True(fehler.All(f => f is null), string.Join("\n", fehler.Where(f => f is not null)));

        // B je Dungeon: das Mittel der Laeufe (jeder Lauf wuerfelt andere Raeume), auf ganze Sekunden
        var b = Enumerable.Range(0, 30).ToDictionary(i => WachtZeiten.Schluessel(i / 10, (i % 10) + 1), i => Math.Round(Enumerable.Range(0, Laeufe).Average(l => zeiten[l, i])));
        if (Environment.GetEnvironmentVariable("LERNPLATTFORM_WACHT_BESTWERTE") is { Length: > 0 } ziel)
        {
            File.WriteAllText(ziel, "{\n" + string.Join(",\n", b.Select(p => $" \"{p.Key}\": {p.Value.ToString(CultureInfo.InvariantCulture)}")) + "\n}\n");
        }
        var belegt = WachtZeiten.Lesen(Datei("wacht_bestwerte.json"));
        Assert.Equal(b.Keys, WachtZeiten.Reihe);
        foreach (var (k, wert) in b) { Assert.True(Math.Abs(belegt.Von(k) - wert) <= wert * 0.1, $"{k}: Datei {belegt.Von(k)}, gespielt {wert}"); }
        Assert.Equal(belegt.Durchlauf, WachtZeiten.Reihe.Sum(belegt.Von));
    }

    /// <summary>Ein Lauf ist ein Lauf: faellt der Held, beginnt der Durchlauf von vorn; die Zeit im Dungeon sammelt Fehlversuche (ARK-39).</summary>
    [Fact]
    public void Zeiten_JeDungeonUndDurchlauf()
    {
        var z = WachtZeiten.Lesen(Datei("wacht_bestwerte.json"));
        var stand = z.LaufBeginnt(new ArkadeBestenstand());
        (stand, var e) = z.Geschafft(stand, 0, 1, 100, "2026-12-27");
        Assert.Equal(100, e.Dungeon.Wert);
        Assert.True(e.Dungeon.NeueBestzeit);
        Assert.Null(e.Durchlauf);
        // in Dungeon 2 gefallen: 50 Sekunden zaehlen fuer Dungeon 2, der Durchlauf beginnt neu
        stand = z.Gefallen(stand, 0, 2, 50);
        stand = z.LaufBeginnt(stand);
        double summe = 0;
        for (var i = 0; i < 30; i++)
        {
            (stand, e) = z.Geschafft(stand, i / 10, (i % 10) + 1, 80, "2026-12-27");
            summe += 80;
            Assert.Equal(i == 1 ? 130 : 80, e.Dungeon.Wert);
            Assert.Equal(i == 29, e.Durchlauf is not null);
        }
        Assert.Equal(summe, e.Durchlauf!.Wert);
        Assert.Equal(10, stand.Liste(ArkadeBestenstand.DurchlaufSchluessel, z.Durchlauf, ArkadeWertung.Zeit).Eintraege.Count);
        Assert.Equal(80, ArkadeBestenstand.Lesen(stand.Schreiben()).Listen["1_01"].EigenerBestwert);
    }
}
