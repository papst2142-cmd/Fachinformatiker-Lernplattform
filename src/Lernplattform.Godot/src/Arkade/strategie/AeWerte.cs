using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Strategie;

public enum Gut { Holz, Stein, Nahrung, Kristall, Bretter, Werkzeug }

public enum Beruf { Arbeiter, Traeger, Speer, Armbrust, Laterne, Kartografin, Professor, Techniker }

public enum GebArt { Lager1, Lager2, Zelt, Holzfaeller, Steinbruch, Sammler, Fischer, Vorrat, Palisade, Tor, Wachturm, Leuchtfeuer, Vorposten, Bruecke,
    // Nico TP1 (27.12.2026): "viel zu wenig zu bauen"
    Saegewerk, Schmiede, Kristallgrube, Acker, Foerster, Uebungsplatz, Heilerzelt, Werkstatt, Blockhaus, Steinmauer, Laternenpfahl, Balliste }

public enum WesenArt { Echse, Baum, Netzweber, Schwarm, Golem, Irrgeist }

public enum QuelleArt { Baum, Fels, Busch, Ader }

/// <summary>Werte eines Wesens (Leben, Schaden je Schlag, Takt, Tempo, Reichweite).</summary>
public sealed class WesenWert
{
    public float Leben { get; set; }
    public float Schaden { get; set; }
    public float Takt { get; set; } = 1;
    public float Tempo { get; set; }
    public float Reichweite { get; set; } = 1.4f;
    public bool Fliegt { get; set; }
}

public sealed class LeuteWert
{
    public float Leben { get; set; }
    public float Schaden { get; set; }
    public float Takt { get; set; } = 1;
    public float Reichweite { get; set; } = 1.5f;
    public float Tempo { get; set; } = 3.6f;
    public float Sicht { get; set; } = 9;
    public int[] Kosten { get; set => field = AeWerte.Voll(value); } = AeWerte.Voll([]);
}

public sealed class GebWert
{
    public int[] Kosten { get; set => field = AeWerte.Voll(value); } = AeWerte.Voll([]);
    public float Arbeit { get; set; } = 20;
    public float Leben { get; set; } = 100;
    public float Radius { get; set; } = 2;
    public int Plaetze { get; set; }
}

/// <summary>Eine Gruppe Wesen einer Nacht: aus welchem Riss (Ost, West, Wald), welche Art, wie viele, ab welcher Sekunde der Nacht.</summary>
public sealed class Welle
{
    public int Nacht { get; set; }
    public string Von { get; set; } = "Ost";
    public WesenArt Art { get; set; }
    public int Anzahl { get; set; }
    public float Ab { get; set; }
    public float Abstand { get; set; } = 6;
}

/// <summary>
/// Alle Zahlen des Prototyps an einer Stelle (Datei <c>arkade/arkade_aeterna_a/werte.json</c>), damit man sie nach Nicos Spiel aendern kann,
/// ohne Code anzufassen. Fehlt ein Wert in der Datei, gilt die Vorgabe hier.
/// </summary>
public sealed class AeWerte
{
    /// <summary>Berechneter Bestwert B (Sekunden Spielzeit) aus der Durchlauf-Probe; die Bestenliste (ARK-39) richtet sich danach. 0 = nicht gemessen.</summary>
    public double Bestwert { get; set; }

    /// <summary>So viele Waren gibt es (Laenge aller Vorrats- und Kostenlisten).</summary>
    public const int Waren = 6;

    /// <summary>Kuerzere Listen (z. B. aus einer aelteren Wertedatei mit vier Waren) auf alle Waren auffuellen.</summary>
    public static int[] Voll(int[] k) => [.. k, .. new int[Math.Max(0, Waren - k.Length)]];
    public float TagSekunden { get; set; } = 600;
    public float NachtSekunden { get; set; } = 180;
    public float DaemmerungSekunden { get; set; } = 40;
    public int[] Start { get; set => field = Voll(value); } = Voll([20, 6, 40, 3]);
    public int StartArbeiter { get; set; } = 4;
    public int StartTraeger { get; set; } = 2;
    public int[] RueckrufKosten { get; set => field = Voll(value); } = Voll([0, 0, 20, 2]);
    public float RueckrufSekunden { get; set; } = 40;
    public float RueckrufAufschlag { get; set; } = 0.5f;
    public float MutVerlustDunkel { get; set; } = 3;
    public float MutGewinnLicht { get; set; } = 6;
    public float MutSchwach { get; set; } = 30;
    public float LichtRadiusLeuchtfeuer { get; set; } = 9;
    public float LichtRadiusLagerfeuer { get; set; } = 8;
    public float LichtRadiusLaterne { get; set; } = 5;
    public float LichtRadiusVorposten { get; set; } = 6;
    public float LichtBrennt { get; set; } = 4;
    public float RissVersiegeln { get; set; } = 8;

    // Neue Gebaeude (Nico TP1): Dauer je Werkstueck (s), Obergrenze im Vorrat, und Wirkung der Hilfsgebaeude
    public float SaegeSekunden { get; set; } = 6;
    public float SchmiedeSekunden { get; set; } = 10;
    public float AckerSekunden { get; set; } = 9;
    public float FoersterSekunden { get; set; } = 10;
    public int HolzReserve { get; set; } = 10;
    public int BretterHoechstens { get; set; } = 40;
    public int WerkzeugHoechstens { get; set; } = 20;
    public float LichtRadiusLaternenpfahl { get; set; } = 4.5f;
    public float HeilerRadius { get; set; } = 9;
    public float HeilerJeSekunde { get; set; } = 2.5f;
    public float WerkstattRadius { get; set; } = 16;
    public float WerkstattJeSekunde { get; set; } = 3;
    public float UebungBonus { get; set; } = 1.3f;
    public float BallisteReichweite { get; set; } = 22;
    public float BallisteSchaden { get; set; } = 45;
    public float BallisteTakt { get; set; } = 3.5f;

    // Nico TP1 (27.12.2026): Risse mit Kaempfern zerstoeren. Leben, Heilen (je Sekunde, erst nach so vielen Sekunden ohne Treffer),
    // Abwehr: so viele Schatten-Echsen alle so viele Sekunden, solange angegriffen wird (die erste Gruppe nach RissAbwehrErste)
    public float RissLeben { get; set; } = 450;
    public float RissHeilen { get; set; } = 3;
    public float RissHeilenNach { get; set; } = 6;
    public float RissAbwehrTakt { get; set; } = 16;
    public float RissAbwehrErste { get; set; } = 3;
    public int RissAbwehrAnzahl { get; set; } = 2;
    public float AhnensteinKristallSekunden { get; set; } = 30;
    public float TraegerLast { get; set; } = 5;
    public float LesenSekunden { get; set; } = 10;
    public float ObeliskSekunden { get; set; } = 25;
    public float SpaehenRadius { get; set; } = 22;
    public float SpaehenTakt { get; set; } = 45;
    public float ReparierenTakt { get; set; } = 60;
    public float TechnikerBonus { get; set; } = 0.25f;

    public Dictionary<Beruf, LeuteWert> Leute { get; set; } = new()
    {
        [Beruf.Arbeiter] = new() { Leben = 40, Schaden = 3, Kosten = [0, 0, 8, 0] },
        [Beruf.Traeger] = new() { Leben = 35, Schaden = 2, Tempo = 4.2f, Kosten = [0, 0, 6, 0] },
        [Beruf.Speer] = new() { Leben = 75, Schaden = 9, Reichweite = 1.8f, Kosten = [6, 0, 15, 0] },
        [Beruf.Armbrust] = new() { Leben = 50, Schaden = 10, Takt = 1.5f, Reichweite = 12, Kosten = [10, 0, 15, 0] },
        [Beruf.Laterne] = new() { Leben = 40, Schaden = 2, Kosten = [0, 0, 8, 1] },
        [Beruf.Kartografin] = new() { Leben = 90, Schaden = 6, Sicht = 20, Tempo = 4f },
        [Beruf.Professor] = new() { Leben = 90, Schaden = 5, Sicht = 11 },
        [Beruf.Techniker] = new() { Leben = 90, Schaden = 7, Sicht = 11 },
    };

    public Dictionary<GebArt, GebWert> Gebaeude { get; set; } = new()
    {
        [GebArt.Lager1] = new() { Kosten = [12, 0, 0, 0], Arbeit = 30, Leben = 400, Radius = 4.5f, Plaetze = 10 },
        [GebArt.Lager2] = new() { Kosten = [40, 20, 0, 0], Arbeit = 60, Leben = 700, Radius = 4.5f, Plaetze = 16 },
        [GebArt.Zelt] = new() { Kosten = [8, 0, 0, 0], Arbeit = 12, Leben = 80, Radius = 1.8f, Plaetze = 4 },
        [GebArt.Holzfaeller] = new() { Kosten = [10, 0, 0, 0], Arbeit = 18, Leben = 120, Radius = 2.2f },
        [GebArt.Steinbruch] = new() { Kosten = [12, 0, 0, 0], Arbeit = 18, Leben = 120, Radius = 2f },
        [GebArt.Sammler] = new() { Kosten = [8, 0, 0, 0], Arbeit = 14, Leben = 100, Radius = 1.8f },
        [GebArt.Fischer] = new() { Kosten = [10, 0, 0, 0], Arbeit = 16, Leben = 100, Radius = 2f },
        [GebArt.Vorrat] = new() { Kosten = [12, 4, 0, 0], Arbeit = 20, Leben = 150, Radius = 2.4f },
        [GebArt.Palisade] = new() { Kosten = [6, 0, 0, 0], Arbeit = 8, Leben = 220, Radius = 2f },
        [GebArt.Tor] = new() { Kosten = [10, 0, 0, 0], Arbeit = 10, Leben = 260, Radius = 2f },
        [GebArt.Wachturm] = new() { Kosten = [20, 12, 0, 0], Arbeit = 30, Leben = 260, Radius = 1.6f },
        [GebArt.Leuchtfeuer] = new() { Kosten = [6, 6, 0, 1], Arbeit = 12, Leben = 150, Radius = 0.8f },
        [GebArt.Vorposten] = new() { Kosten = [20, 8, 0, 0], Arbeit = 30, Leben = 260, Radius = 2.4f },
        [GebArt.Bruecke] = new() { Kosten = [40, 10, 0, 0], Arbeit = 45, Leben = 1000, Radius = 0 },
        // Reihenfolge der Kosten: Holz, Stein, Nahrung, Lichtkristall, Bretter, Werkzeug
        [GebArt.Saegewerk] = new() { Kosten = [16, 4], Arbeit = 22, Leben = 150, Radius = 2.4f },
        [GebArt.Schmiede] = new() { Kosten = [10, 14, 0, 0, 6], Arbeit = 26, Leben = 200, Radius = 2.2f },
        [GebArt.Kristallgrube] = new() { Kosten = [12, 6, 0, 0, 4, 2], Arbeit = 26, Leben = 160, Radius = 2f },
        [GebArt.Acker] = new() { Kosten = [8, 0, 6], Arbeit = 14, Leben = 80, Radius = 2.6f },
        [GebArt.Foerster] = new() { Kosten = [12, 2], Arbeit = 16, Leben = 110, Radius = 2f },
        [GebArt.Uebungsplatz] = new() { Kosten = [12, 4, 0, 0, 8], Arbeit = 24, Leben = 200, Radius = 2.8f },
        [GebArt.Heilerzelt] = new() { Kosten = [6, 0, 10, 0, 4], Arbeit = 16, Leben = 110, Radius = 2f },
        [GebArt.Werkstatt] = new() { Kosten = [10, 8, 0, 0, 8, 3], Arbeit = 26, Leben = 200, Radius = 2.4f },
        [GebArt.Blockhaus] = new() { Kosten = [10, 6, 0, 0, 12], Arbeit = 30, Leben = 260, Radius = 2.9f, Plaetze = 8 },
        [GebArt.Steinmauer] = new() { Kosten = [0, 8], Arbeit = 12, Leben = 520, Radius = 2f },
        [GebArt.Laternenpfahl] = new() { Kosten = [3, 0, 0, 0, 2], Arbeit = 6, Leben = 60, Radius = 0.5f },
        [GebArt.Balliste] = new() { Kosten = [10, 14, 0, 0, 12, 4], Arbeit = 36, Leben = 320, Radius = 1.8f },
    };

    public Dictionary<WesenArt, WesenWert> Wesen { get; set; } = new()
    {
        [WesenArt.Echse] = new() { Leben = 30, Schaden = 6, Tempo = 3.3f },
        [WesenArt.Baum] = new() { Leben = 140, Schaden = 14, Takt = 1.6f, Tempo = 1.5f, Reichweite = 2.2f },
        [WesenArt.Netzweber] = new() { Leben = 45, Schaden = 4, Takt = 1.4f, Tempo = 2.4f, Reichweite = 8 },
        [WesenArt.Schwarm] = new() { Leben = 22, Schaden = 3, Takt = 0.8f, Tempo = 4.6f, Reichweite = 1.2f, Fliegt = true },
        [WesenArt.Golem] = new() { Leben = 600, Schaden = 25, Takt = 2, Tempo = 1.6f, Reichweite = 2.6f },
        [WesenArt.Irrgeist] = new() { Leben = 40, Schaden = 0, Takt = 1, Tempo = 2.2f, Reichweite = 5, Fliegt = true },
    };

    public List<Welle> Wellen { get; set; } =
    [
        new() { Nacht = 1, Von = "Ost", Art = WesenArt.Echse, Anzahl = 10, Ab = 5, Abstand = 9 },
        new() { Nacht = 1, Von = "Ost", Art = WesenArt.Netzweber, Anzahl = 2, Ab = 40, Abstand = 30 },
        new() { Nacht = 1, Von = "Ost", Art = WesenArt.Baum, Anzahl = 1, Ab = 70 },
        new() { Nacht = 2, Von = "Ost", Art = WesenArt.Echse, Anzahl = 14, Ab = 5, Abstand = 7 },
        new() { Nacht = 2, Von = "Ost", Art = WesenArt.Netzweber, Anzahl = 3, Ab = 30, Abstand = 20 },
        new() { Nacht = 2, Von = "Ost", Art = WesenArt.Baum, Anzahl = 3, Ab = 50, Abstand = 25 },
        new() { Nacht = 2, Von = "West", Art = WesenArt.Echse, Anzahl = 10, Ab = 10, Abstand = 8 },
        new() { Nacht = 2, Von = "West", Art = WesenArt.Baum, Anzahl = 2, Ab = 60, Abstand = 30 },
        // SPIELREGEL aus dem Bau (AEA-8 Abschnitt 6, angenommen Weisung AE-33 Antwort 2a): Wald-Wellen in Nacht 2.
        // Nacht 2: auch die Wildnis selbst greift an (kommt, auch wenn die Risse zu sind)
        new() { Nacht = 2, Von = "Wald", Art = WesenArt.Echse, Anzahl = 10, Ab = 15, Abstand = 5 },
        new() { Nacht = 2, Von = "Wald", Art = WesenArt.Netzweber, Anzahl = 3, Ab = 35, Abstand = 15 },
        new() { Nacht = 2, Von = "Wald", Art = WesenArt.Baum, Anzahl = 3, Ab = 60, Abstand = 20 },
        new() { Nacht = 2, Von = "Wald", Art = WesenArt.Schwarm, Anzahl = 6, Ab = 20, Abstand = 12 },
        new() { Nacht = 2, Von = "Wald", Art = WesenArt.Irrgeist, Anzahl = 4, Ab = 45, Abstand = 25 },
    ];

    private static readonly JsonSerializerOptions Optionen = new() { WriteIndented = true, IncludeFields = true, Converters = { new System.Text.Json.Serialization.JsonStringEnumConverter() } };

    public static AeWerte Laden(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return new AeWerte();
        }
        var w = JsonSerializer.Deserialize<AeWerte>(text, Optionen) ?? new AeWerte();
        // eine Datei ohne die neueren Gebaeude, Leute oder Wesen behaelt dafuer die Vorgaben
        var vorgabe = new AeWerte();
        foreach (var (k, v) in vorgabe.Gebaeude) { w.Gebaeude.TryAdd(k, v); }
        foreach (var (k, v) in vorgabe.Leute) { w.Leute.TryAdd(k, v); }
        foreach (var (k, v) in vorgabe.Wesen) { w.Wesen.TryAdd(k, v); }
        return w;
    }

    public string Text() => JsonSerializer.Serialize(this, Optionen);
}
