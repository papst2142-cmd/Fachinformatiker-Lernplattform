using System.Text.Json;

namespace Lernplattform.GodotTeil.Arkade.Wacht;

/// <summary>
/// Weisung ARK-39 (Nico: Zeit je Level und ganzer Durchlauf, Bestenliste): ein Dungeon ist ein Level, alle dreissig hintereinander sind der
/// Durchlauf; wer faellt und denselben Dungeon noch einmal versucht, nimmt die Zeit mit (Nico 28.12.: dort weitermachen, wo man war). Listen und Uhr kommen aus der Arkade-Grundlage (<see cref="ArkadeBestenstand"/>), hier stehen nur die belegten Bestwerte
/// (<c>daten/wacht_bestwerte.json</c>, gespielt vom <see cref="WachtDurchspieler"/>: alles besiegt, alle Truhen und Tafeln) und wann was zaehlt.
/// </summary>
public sealed record WachtZeiten(IReadOnlyDictionary<string, double> Dungeons)
{
    public sealed record Ergebnis(ArkadeErgebnis Dungeon, ArkadeErgebnis? Durchlauf);

    /// <summary>Schluessel eines Dungeons: Abschnitt 1 bis 3, Nummer 01 bis 10.</summary>
    public static string Schluessel(int abschnitt, int nummer) => $"{abschnitt + 1}_{nummer:00}";

    public static readonly IReadOnlyList<string> Reihe = [.. Enumerable.Range(0, 30).Select(i => Schluessel(i / 10, (i % 10) + 1))];

    public double Von(string schluessel) => Dungeons.TryGetValue(schluessel, out var b) ? b : throw new KeyNotFoundException("Kein Bestwert fuer " + schluessel);

    /// <summary>Der ganze Durchlauf hat seinen eigenen Wert (Nico, ARK-90: ein Lauf, der alles einsammelt). Die Summe der Dungeons waere zu lang: dort zaehlt je der langsamste gewuerfelte.</summary>
    public double Durchlauf => Von(ArkadeBestenstand.DurchlaufSchluessel);

    public static WachtZeiten Lesen(string json) => new(JsonSerializer.Deserialize<Dictionary<string, double>>(json) ?? throw new JsonException("wacht_bestwerte.json ist leer"));

    /// <summary>Neuer Lauf: immer ab Dungeon 1, ein angefangener Durchlauf ist damit vorbei (die Raeume sind andere).</summary>
    public ArkadeBestenstand LaufBeginnt(ArkadeBestenstand s) => s with { Uhr = (s.Uhr with { Naechster = -1, Durchlauf = 0 }).Anfangen(Reihe[0], Reihe) };

    /// <summary>Ein einzeln gewaehlter Dungeon: der angefangene Durchlauf ist vorbei, ausser man faengt mit dem ersten wieder von vorn an.</summary>
    public ArkadeBestenstand Gewaehlt(ArkadeBestenstand s, string schluessel) => schluessel == Reihe[0] ? LaufBeginnt(s) : s with { Uhr = s.Uhr with { Naechster = -1, Durchlauf = 0 } };

    /// <summary>Gefallen oder verlassen: die Zeit zaehlt als Fehlversuch dieses Dungeons.</summary>
    public ArkadeBestenstand Gefallen(ArkadeBestenstand s, int abschnitt, int nummer, double sekunden) => s with { Uhr = s.Uhr.Zaehlen(Schluessel(abschnitt, nummer), sekunden, Reihe) };

    /// <summary>Die Treppe hinab (oder der letzte Boss): Zeit eintragen, nach Dungeon 30 auch den Durchlauf.</summary>
    public (ArkadeBestenstand Stand, Ergebnis Ergebnis) Geschafft(ArkadeBestenstand s, int abschnitt, int nummer, double sekunden, string datum)
    {
        var k = Schluessel(abschnitt, nummer);
        var (uhr, zeit, lauf) = s.Uhr.Geschafft(k, sekunden, Reihe);
        s = s with { Uhr = uhr };
        var (liste, e) = s.Liste(k, Von(k), ArkadeWertung.Zeit).Eintragen(zeit, datum);
        s = s.Mit(k, liste);
        if (lauf is not { } gesamt) { return (s, new(e, null)); }
        var (alles, g) = s.Liste(ArkadeBestenstand.DurchlaufSchluessel, Durchlauf, ArkadeWertung.Zeit).Eintragen(gesamt, datum);
        return (s.Mit(ArkadeBestenstand.DurchlaufSchluessel, alles), new(e, g));
    }
}
