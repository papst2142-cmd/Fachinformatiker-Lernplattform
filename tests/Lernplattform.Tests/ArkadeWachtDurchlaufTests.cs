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
    /// <summary>Ganze Durchlaeufe je Test; wer neue Bestwerte schreibt (LERNPLATTFORM_WACHT_BESTWERTE = Zieldatei), wuerfelt 40.</summary>
    private static readonly string? Ziel = Environment.GetEnvironmentVariable("LERNPLATTFORM_WACHT_BESTWERTE");
    private static readonly int Laeufe = Ziel is { Length: > 0 } ? 40 : 10;

    /// <summary>Startzahl je Lauf: im Test 1 bis 8 und dazu 16 und 33, an denen der Probespieler im Boss von Abschnitt 2 haengen blieb (Fund AR-25).</summary>
    private static int Startzahl(int lauf) => Ziel is { Length: > 0 } || lauf < 8 ? lauf + 1 : lauf == 8 ? 16 : 33;

    private static string Datei(string name) => File.ReadAllText(Path.Combine(Pfade.Wurzel, "arkade", "arkade_laternenwacht", "daten", name));

    [Fact]
    public void AlleDungeons_SindDurchspielbar_UndBelegenDieBestwerte()
    {
        var (zahlen, bausteine) = (WachtZahlen.Lesen(Datei("wacht_zahlen.json")), WachtBausteine.Lesen(Datei("wacht_bausteine.json")));
        var (zeiten, fehler) = (new double[Laeufe, 30], new string[Laeufe]);
        Parallel.For(0, Laeufe, new ParallelOptions { MaxDegreeOfParallelism = 4 }, l =>
        {
            var s = new WachtDurchspieler(zahlen, bausteine, Startzahl(l));
            for (var i = 0; i < 30; i++)
            {
                if (s.Dungeon(i / 10, (i % 10) + 1) is not { } t) { fehler[l] = $"Startzahl {Startzahl(l)}: {s.Woran}"; return; }
                zeiten[l, i] = t;
            }
        });
        // beim Schreiben neuer Bestwerte zaehlen die Laeufe, die bis zum letzten Boss kommen; im Test muessen es alle sein
        if (Ziel is not { Length: > 0 }) { Assert.True(fehler.All(f => f is null), string.Join("\n", fehler.Where(f => f is not null))); }

        // Weisung ARK-93: Platz 1 jeder Liste ist erreichbar, nicht nur im Mittel, sondern in jedem gewuerfelten Lauf und mit allem eingesammelt
        var belegt = WachtZeiten.Lesen(Datei("wacht_bestwerte.json"));
        var erster = ArkadeBestenliste.Faktoren(ArkadeWertung.Zeit).Erster;
        double Langsamster(int i) => Enumerable.Range(0, Laeufe).Where(l => fehler[l] is null).Max(l => zeiten[l, i]);
        if (Ziel is { Length: > 0 })
        {
            // der heutige Wert bleibt, wo er immer erreichbar ist; sonst gilt der langsamste Lauf
            var neu = WachtZeiten.Reihe.Select((k, i) => (k, B: Math.Max(belegt.Von(k), Math.Ceiling(Langsamster(i) / erster)))).Append((ArkadeBestenstand.DurchlaufSchluessel, belegt.Durchlauf));
            File.WriteAllText(Ziel, "{\n" + string.Join(",\n", neu.Select(p => $" \"{p.Item1}\": {p.Item2.ToString(CultureInfo.InvariantCulture)}")) + "\n}\n");
            File.WriteAllLines(Ziel + ".csv", Enumerable.Range(0, Laeufe).Where(l => fehler[l] is null).Select(l => string.Join(";", Enumerable.Range(0, 30).Select(i => zeiten[l, i].ToString("0.0", CultureInfo.InvariantCulture)))));
            File.WriteAllLines(Ziel + ".fehler", fehler.Where(f => f is not null));
            return;
        }
        for (var i = 0; i < 30; i++)
        {
            var (k, platz1) = (WachtZeiten.Reihe[i], belegt.Von(WachtZeiten.Reihe[i]) * erster);
            Assert.True(Langsamster(i) <= platz1, $"{k}: Platz 1 {platz1:0} s, langsamster Lauf {Langsamster(i):0} s");
            // und nicht verschenkt: der langsamste Lauf bleibt in der Naehe
            Assert.True(Langsamster(i) >= platz1 * 0.7, $"{k}: Platz 1 {platz1:0} s, langsamster Lauf nur {Langsamster(i):0} s");
        }
        Assert.All(Enumerable.Range(0, Laeufe), l => Assert.InRange(Enumerable.Range(0, 30).Sum(i => zeiten[l, i]), belegt.Durchlauf * erster * 0.7, belegt.Durchlauf * erster));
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
