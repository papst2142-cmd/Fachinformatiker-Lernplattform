using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Zahlenwerte des Spiels aus <c>werte.json</c> des Pakets (Startwerte aus dem Konzept „Neustart“, Kapitel 2, 3 und 6).</summary>
public sealed record Werte
{
    public required float LaufTempo { get; init; }
    public required float Beschleunigung { get; init; }
    public required float BeschleunigungLuft { get; init; }

    /// <summary>Hoehe und Weite des einfachen Sprungs bei vollem Lauf; daraus folgen Schwerkraft und Absprung.</summary>
    public required float SprungHoehe { get; init; }
    public required float SprungWeite { get; init; }

    /// <summary>Hoehe des Doppelsprungs, wenn der zweite Sprung am hoechsten Punkt kommt.</summary>
    public required float DoppelHoehe { get; init; }

    /// <summary>Losgelassene Taste: der Rest des Aufstiegs wird auf diesen Anteil gekuerzt.</summary>
    public required float KurzAnteil { get; init; }

    /// <summary>So lange zaehlt ein Sprung nach der Kante noch (s).</summary>
    public required float KantenZeit { get; init; }

    /// <summary>So lange wird ein zu frueher Druck bei der Landung nachgeholt (s).</summary>
    public required float MerkZeit { get; init; }

    public required int Herzen { get; init; }
    public required int HerzenRuhig { get; init; }
    public required float Unverwundbar { get; init; }
    public required int ZellenJeHerz { get; init; }

    public required float SchussTempo { get; init; }
    public required float SchussRadius { get; init; }
    public required float Ankuendigung { get; init; }
    public required float Pause { get; init; }
    public required float PauseRuhig { get; init; }

    /// <summary>So weit (waagerecht) sieht ein Gegner; kleiner als die halbe Bildbreite, damit nie von ausserhalb geschossen wird.</summary>
    public required float Sicht { get; init; }

    public required int KrabblerLeben { get; init; }
    public required float KrabblerTempo { get; init; }
    public required int AugeLeben { get; init; }
    public required float AugeTempo { get; init; }

    public required int PingLadungen { get; init; }
    public required int PingLadungenRuhig { get; init; }
    public required float PingLaden { get; init; }

    public required IReadOnlyList<Waffe> Waffen { get; init; }

    public float Schwerkraft => 8 * SprungHoehe * LaufTempo * LaufTempo / (SprungWeite * SprungWeite);
    public float Absprung => MathF.Sqrt(2 * Schwerkraft * SprungHoehe);
    public float Zweiter => MathF.Sqrt(2 * Schwerkraft * (DoppelHoehe - SprungHoehe));

    public static Werte Lesen(string json) => JsonSerializer.Deserialize<Werte>(json, Json.Art) ?? throw new FormatException("werte.json ist leer");
}

/// <param name="JeSekunde">Schuesse (Salven) je Sekunde.</param>
/// <param name="Winkel">Je Strahl der Winkel in Grad zur Zielrichtung.</param>
public sealed record Waffe(string Name, string Modell, float JeSekunde, int Schaden, float Tempo, float Weite, IReadOnlyList<float> Winkel);

internal static class Json
{
    public static readonly JsonSerializerOptions Art = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };
}
