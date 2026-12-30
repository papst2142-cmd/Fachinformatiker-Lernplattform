using System.Text.Json;
using System.Text.Json.Serialization;
using Godot;
using Lernplattform.GodotTeil;
using FileAccess = Godot.FileAccess;

namespace Lernplattform.GodotSpiel.Arkade.Verteidigung;

/// <summary>Was das Spiel ausser den Bestzeiten behaelt (<c>stand.json</c>). Felder einer neueren Fassung bleiben erhalten.</summary>
public sealed record DrSpielstand
{
    public const int AktuellesFormat = 1;

    public int Format { get; init; } = AktuellesFormat;

    /// <summary>Beste Sterne je geschaffter Mission.</summary>
    public Dictionary<string, int> Sterne { get; init; } = [];

    /// <summary>Wie oft man jedem Wesen begegnet ist: danach oeffnet sich die Wesen-Chronik.</summary>
    public Dictionary<string, int> Begegnungen { get; init; } = [];

    /// <summary>Zuletzt gewaehlter Kommandant.</summary>
    public string Drache { get; set; } = "";

    /// <summary>Die eine Tafel mit der Bedienung war schon zu sehen (nur beim ersten Start).</summary>
    public bool BedienungGesehen { get; set; }

    [JsonExtensionData]
    public Dictionary<string, JsonElement>? Rest { get; init; }
}

/// <summary>Spielstand und Bestenlisten im Speicherort des Spiels. Jede Aenderung wird sofort sicher geschrieben (erst daneben, dann getauscht).</summary>
public sealed class DrStand
{
    public const string Datei = "stand.json";

    private static readonly JsonSerializerOptions Art = new() { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower };

    private readonly ArkadeKontext _kontext;
    private readonly DrWerte _werte;
    private readonly DrSpielstand _stand;
    private ArkadeBestenstand _zeiten;

    public DrStand(ArkadeKontext kontext, DrWerte werte)
    {
        (_kontext, _werte) = (kontext, werte);
        _stand = Lesen(kontext.Speicherort + Datei);
        _zeiten = ArkadeBestenTafel.Laden(kontext);
        Reihe = [.. werte.Missionen.Keys];
    }

    /// <summary>Die Missionen in der Reihenfolge der Geschichte: jede oeffnet die naechste, alle zusammen sind der Durchlauf.</summary>
    public IReadOnlyList<string> Reihe { get; }

    public int Sterne(string mission) => _stand.Sterne.GetValueOrDefault(mission);

    public int AlleSterne => _stand.Sterne.Values.Sum();

    public bool Frei(string mission) => Reihe.ToList().IndexOf(mission) is var i && (i == 0 || (i > 0 && Sterne(Reihe[i - 1]) > 0));

    public int Begegnungen(string wesen) => _stand.Begegnungen.GetValueOrDefault(wesen);

    /// <summary>So viele Zeilen der Chronik sind zu diesem Wesen offen.</summary>
    public int Zeilen(string wesen) => _werte.Chronik.Schwellen.Count(s => Begegnungen(wesen) >= s);

    public string Drache
    {
        get => _stand.Drache;
        set => _stand.Drache = value;
    }

    public bool BedienungGesehen => _stand.BedienungGesehen;

    public void BedienungZeigen()
    {
        _stand.BedienungGesehen = true;
        Schreiben();
    }

    /// <summary>Zaehlt eine Begegnung; wahr, wenn damit eine Zeile der Chronik aufgeht.</summary>
    public bool Begegnen(string wesen)
    {
        var vorher = Zeilen(wesen);
        _stand.Begegnungen[wesen] = Begegnungen(wesen) + 1;
        return Zeilen(wesen) > vorher;
    }

    // ---------------- Zeiten (ARK-39)
    /// <summary>Bestwert B einer Liste in Sekunden; der ganze Durchlauf ist die Summe der Missionen.</summary>
    public int Bestwert(string liste) => liste == ArkadeBestenstand.DurchlaufSchluessel ? _werte.Missionen.Values.Sum(m => m.Bestwert) : _werte.Missionen[liste].Bestwert;

    public ArkadeBestenliste Liste(string liste) => _zeiten.Liste(liste, Bestwert(liste), ArkadeWertung.Zeit);

    public double Spielzeit => _zeiten.Spielzeit;

    public void Anfangen(string mission) => _zeiten = _zeiten with { Uhr = _zeiten.Uhr.Anfangen(mission, Reihe) };

    /// <summary>Verloren, neu begonnen oder verlassen: die Zeit zaehlt zur Mission dazu, bis sie geschafft ist.</summary>
    public void Versuch(string mission, double sekunden)
    {
        _zeiten = _zeiten.Gespielt(sekunden) with { Uhr = _zeiten.Uhr.Zaehlen(mission, sekunden, Reihe) };
        Schreiben();
    }

    public (ArkadeErgebnis Mission, ArkadeErgebnis? Durchlauf) Geschafft(string mission, int sterne, double sekunden)
    {
        var (uhr, zeit, durchlauf) = _zeiten.Uhr.Geschafft(mission, sekunden, Reihe);
        _zeiten = _zeiten.Gespielt(sekunden) with { Uhr = uhr };
        var ergebnis = Eintragen(mission, zeit);
        var ganz = durchlauf is { } d ? Eintragen(ArkadeBestenstand.DurchlaufSchluessel, d) : null;
        _stand.Sterne[mission] = Math.Max(Sterne(mission), sterne);
        Schreiben();
        return (ergebnis, ganz);
    }

    private ArkadeErgebnis Eintragen(string liste, double zeit)
    {
        var (neu, ergebnis) = Liste(liste).Eintragen(zeit, ArkadeBestenTafel.Heute());
        _zeiten = _zeiten.Mit(liste, neu);
        return ergebnis;
    }

    // ---------------- Dateien
    private static DrSpielstand Lesen(string pfad)
    {
        try
        {
            return FileAccess.FileExists(pfad) && JsonSerializer.Deserialize<DrSpielstand>(FileAccess.GetFileAsString(pfad), Art) is { Sterne: not null, Begegnungen: not null, Drache: not null } s ? s : new();
        }
        catch (JsonException)
        {
            return new();   // beschaedigt: neu anfangen statt abstuerzen
        }
    }

    public void Schreiben()
    {
        ArkadeBestenTafel.Speichern(_kontext, _zeiten);
        if (_stand.Format > DrSpielstand.AktuellesFormat)
        {
            return;   // eine neuere Fassung hat sie geschrieben, ihre Angaben gingen sonst verloren
        }
        var ziel = _kontext.Speicherort + Datei;
        using (var f = FileAccess.Open(ziel + ".neu", FileAccess.ModeFlags.Write))
        {
            if (f is null || !f.StoreString(JsonSerializer.Serialize(_stand, Art)))
            {
                _kontext.Protokoll?.Invoke("Speichern ging nicht: " + Datei);
                return;
            }
        }
        DirAccess.RenameAbsolute(ziel + ".neu", ziel);
    }
}
