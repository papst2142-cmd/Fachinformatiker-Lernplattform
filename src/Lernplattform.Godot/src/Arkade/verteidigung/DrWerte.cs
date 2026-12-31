using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>
/// Alle Zahlen und Texte der Spielregeln aus <c>werte.json</c> im Spielordner (Plan AEB-21 Abschnitt 3). Die Wesen und Missionen stammen aus den
/// Tabellen WESEN und LEVEL des Plans AEB-14; Preise, Schaden und Takt sind mit der Regelprobe eingestellt (<see cref="DrRegelprobe"/>).
/// Unbekannte oder fehlende Felder sind ein Fehler, damit ein Tippfehler nicht still die Vorgabe 0 ergibt.
/// </summary>
public sealed record DrWerte
{
    public required int SchrittJeSekunde { get; init; }
    public required float SchwachMal { get; init; }
    public required float ResistentMal { get; init; }
    public required int ObeliskLeben { get; init; }

    /// <summary>Ab wie viel uebrigem Leben es 1, 2 und 3 Sterne gibt.</summary>
    public required int[] SterneAbLeben { get; init; }
    public required float LebenJePunkt { get; init; }

    /// <summary>Um diesen Anteil haelt ein Wesen je Welle mehr aus.</summary>
    public required float LebenJeWelle { get; init; }
    public required float TempoSockel { get; init; }
    public required float TempoJePunkt { get; init; }
    public required int KristalleJeLeben { get; init; }

    /// <summary>Pause zwischen zwei Gruppen einer Welle in Sekunden.</summary>
    public required float GruppenPause { get; init; }

    /// <summary>So lange nach dem letzten Wesen einer Welle kommt die naechste von selbst; frueher rufen gibt je Sekunde einen Bonus.</summary>
    public required float NaechsteWelleNach { get; init; }
    public required float BonusJeSekunde { get; init; }

    /// <summary>Kristalle, wenn alle Wesen einer Welle weg sind.</summary>
    public required int WellenLohn { get; init; }
    public required float VerkaufAnteil { get; init; }

    /// <summary>So lange bleibt ein enthuelltes Wesen sichtbar, nachdem es den Ring des Wachpostens verlassen hat.</summary>
    public required float EnthuelltNach { get; init; }
    public required string[] StufenNamen { get; init; }
    public required Dictionary<string, string> Elemente { get; init; }
    public required Dictionary<string, DrTurmArt> Tuerme { get; init; }
    public required DrGiftbund Giftbund { get; init; }
    public required Dictionary<string, DrWesenArt> Wesen { get; init; }
    public required Dictionary<string, DrDrachenArt> Drachen { get; init; }
    public required DrDirekt Direkt { get; init; }
    public required Dictionary<string, DrMission> Missionen { get; init; }

    /// <summary>Gebiete der Missionskarte: Kennung, Name, Zahl der Missionen.</summary>
    public required JsonElement[][] KarteGebiete { get; init; }
    public required DrChronik Chronik { get; init; }

    public static DrWerte Lesen(string json)
    {
        var w = JsonSerializer.Deserialize<DrWerte>(json, new JsonSerializerOptions
        {
            PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
            UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        }) ?? throw new InvalidOperationException("werte.json ist leer.");
        return w;
    }

    public float Faktor(string element, DrWesenArt wesen) => element.Length == 0 ? 1
        : wesen.Schwach.Contains(element) ? SchwachMal
        : wesen.Resistent.Contains(element) ? ResistentMal
        : 1;

    /// <summary>
    /// Die Gruppen einer Welle (ab 0) wie im Plan AEB-14: aus dem Budget wird je Wesen eine Anzahl (Leben = Kosten), das Tempo bestimmt den Abstand.
    /// </summary>
    public IReadOnlyList<DrGruppe> Welle(DrMission m, int welle)
    {
        var budget = m.Budget + (3.0 * welle);
        return [.. m.Mischung.Select(teil =>
        {
            var (art, anteil) = (teil[0].GetString()!, teil[1].GetDouble());
            var w = Wesen[art];
            var anzahl = Math.Max(1, (int)Math.Round(budget * anteil / w.Leben, MidpointRounding.AwayFromZero));
            var abstand = Math.Round(Math.Max(0.6, (2.6 - (0.3 * w.Tempo)) * (1 - (0.04 * welle))), 1, MidpointRounding.AwayFromZero);
            return new DrGruppe(art, anzahl, (float)abstand);
        })];
    }
}

public sealed record DrTurmArt
{
    public required string Name { get; init; }

    /// <summary>Element des Schadens; leer = keins (Tuerme der Menschen).</summary>
    public required string Element { get; init; }

    /// <summary>Wie er angreift: splitter, pfeil, kugel, wolke.</summary>
    public required string Form { get; init; }

    /// <summary>Tempo des Geschosses in Metern je Sekunde.</summary>
    public required float Flug { get; init; }
    public required string Text { get; init; }
    public required DrTurmStufe[] Stufen { get; init; }
}

public sealed record DrTurmStufe
{
    public required int Preis { get; init; }

    /// <summary>Schaden je Treffer, beim Giftkelch je Sekunde in der Wolke.</summary>
    public required float Schaden { get; init; }
    public required float Takt { get; init; }
    public required float Reichweite { get; init; }

    /// <summary>Umkreis des Einschlags oder der Wolke; 0 = nur das Ziel.</summary>
    public float Radius { get; init; }
    public float Dauer { get; init; }

    /// <summary>Nur Wachposten: um diesen Anteil weiter reichen die Tuerme in seinem Ring.</summary>
    public float MehrReichweite { get; init; }
}

public sealed record DrGiftbund
{
    public required float SchadenMal { get; init; }
    public required float Dauer { get; init; }
    public required string[] Text { get; init; }
}

public sealed record DrWesenArt
{
    public required string Name { get; init; }
    public required string Rolle { get; init; }
    public required string[] Schwach { get; init; }
    public required string[] Resistent { get; init; }
    public required int Tempo { get; init; }

    /// <summary>1 wenig bis 5 sehr viel; zugleich Kosten im Budget der Welle und Leben, das der Obelisk verliert.</summary>
    public required int Leben { get; init; }
    public required float Radius { get; init; }
    public required bool Unsichtbar { get; init; }
    public required string Verhalten { get; init; }
}

public sealed record DrDrachenArt
{
    public required string Name { get; init; }
    public required string Element { get; init; }
    public required float Tempo { get; init; }
    public required float Reichweite { get; init; }
    public required float Schaden { get; init; }
    public required float Takt { get; init; }
    public required float Flug { get; init; }
    public required DrFaehigkeit Faehigkeit { get; init; }
}

public sealed record DrFaehigkeit
{
    public required string Name { get; init; }

    /// <summary>wand haelt Wesen auf, wolke vergiftet sie.</summary>
    public required string Art { get; init; }
    public required float Radius { get; init; }
    public required float Dauer { get; init; }
    public required float Schaden { get; init; }

    /// <summary>So weit vom Drachen darf das Ziel liegen.</summary>
    public required float Weite { get; init; }
    public required float Abklingzeit { get; init; }
    public required string Text { get; init; }
}

/// <summary>Direkte Steuerung des Drachen (Nico, AE-63 Punkt 1).</summary>
public sealed record DrDirekt
{
    public required float SchussWeite { get; init; }

    /// <summary>So nah muss ein Schuss an der Mitte eines Wesens vorbeikommen (zusaetzlich zu dessen Radius).</summary>
    public required float TrefferBreite { get; init; }
    public required float AbstandHindernis { get; init; }

    /// <summary>Wer selbst fliegt und zielt, trifft staerker als der Drache allein: der Lohn fuer die Muehe.</summary>
    public required float SchadenMal { get; init; }
}

public sealed record DrMission
{
    public required string Gebiet { get; init; }
    public required string Titel { get; init; }
    public required string Karte { get; init; }
    public required int Wellen { get; init; }
    public required int Budget { get; init; }

    /// <summary>Je Wesen Kennung und Anteil am Budget, in der Reihenfolge der Gruppen.</summary>
    public required JsonElement[][] Mischung { get; init; }
    public required string[] Neu { get; init; }
    public required string[] Tuerme { get; init; }

    /// <summary>Wer zur Wahl steht; der erste ist vorgewaehlt.</summary>
    public required string[] Drachen { get; init; }
    public required int Kristalle { get; init; }

    /// <summary>Bestwert B in Sekunden Spielzeit: beste Zeit des Probespielers nach den echten Regeln (ARK-39, ARK-93).</summary>
    public required int Bestwert { get; init; }
}

public sealed record DrChronik
{
    /// <summary>Ab so vielen Begegnungen geht je eine Zeile auf: was, wurde, schwach, stark.</summary>
    public required int[] Schwellen { get; init; }
    public required string Hinweis { get; init; }
    public required Dictionary<string, DrChronikText> Texte { get; init; }
}

public sealed record DrChronikText
{
    public required string Was { get; init; }
    public required string Wurde { get; init; }
    public required string Schwach { get; init; }
    public required string Stark { get; init; }
}

public readonly record struct DrGruppe(string Art, int Anzahl, float Abstand);
