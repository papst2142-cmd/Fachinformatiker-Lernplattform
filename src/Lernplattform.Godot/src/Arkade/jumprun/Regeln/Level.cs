using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Ein Level aus dem Paket. Maße in Metern, x nach rechts, y nach oben.</summary>
public sealed record Level
{
    public required string Name { get; init; }
    public required float StartX { get; init; }
    public required float StartY { get; init; }

    /// <summary>Unter dieser Hoehe ist man abgestuerzt.</summary>
    public required float Abgrund { get; init; }

    /// <summary>Fester Boden von <c>Von</c> bis <c>Bis</c>, Oberkante <c>Y</c>, nach unten offen.</summary>
    public required IReadOnlyList<Boden> Boeden { get; init; }

    /// <summary>Schwebende Platten: von unten durchspringbar, von oben fest.</summary>
    public IReadOnlyList<Platte> Platten { get; init; } = [];

    /// <summary>Feste Kisten von je einem Meter, <c>X</c>/<c>Y</c> = linke untere Ecke.</summary>
    public IReadOnlyList<Kisten> Kisten { get; init; } = [];

    public IReadOnlyList<Luefter> Luefter { get; init; } = [];
    public IReadOnlyList<GegnerAngabe> Gegner { get; init; } = [];
    public IReadOnlyList<Ding> Dinge { get; init; } = [];
    public IReadOnlyList<Zellen> Zellen { get; init; } = [];
    public IReadOnlyList<Spruch> Sprueche { get; init; } = [];
    public IReadOnlyList<Schild> Schilder { get; init; } = [];

    public static Level Lesen(string json) => JsonSerializer.Deserialize<Level>(json, Json.Art) ?? throw new FormatException("Level ist leer");
}

public sealed record Boden(float Von, float Bis, float Y);

public sealed record Platte(float X, float Y, float Breite);

public sealed record Kisten(float X, float Y, int Breit, int Hoch);

public sealed record Luefter(float X, float Y, float Hoehe, float Halb, float Tempo);

/// <param name="Art"><c>krabbler</c> oder <c>auge</c>.</param>
/// <param name="Schiesst">false = noch ohne Strom in den Kanonen.</param>
public sealed record GegnerAngabe(string Art, float Von, float Bis, float Y, bool Schiesst = true);

/// <param name="Art"><c>pult</c>, <c>schalter</c> (Ziel), <c>ping</c>, <c>waffe</c>, <c>karte</c>, <c>truhe</c>.</param>
/// <param name="Text">Hinweis, solange man davorsteht, oder Notiz der Karte.</param>
public sealed record Ding(string Art, float X, float Y, string Text = "");

public sealed record Zellen(float X, float Y, int Anzahl, float Dx = 1, float Dy = 0);

/// <summary>Ein kurzer Satz, der beim Vorbeilaufen (<c>X</c>) oder nach einem Ereignis (<c>Nach</c>, z. B. <c>pult1</c>) kommt.</summary>
/// <param name="Tasten">Aufgaben aus <c>ArkadeBelegung</c>, deren Tasten daneben stehen.</param>
public sealed record SchildZeile(string Text, string[]? Tasten = null, string Klein = "");

/// <summary>Tafel im Hintergrund mit Hinweisen zur Steuerung; <c>Y</c> = Boden, auf dem sie steht.</summary>
public sealed record Schild(float X, float Y, SchildZeile[] Zeilen, float Breite = 4.6f);

public sealed record Spruch(string Wer, string Text, float Dauer, float? X = null, string Nach = "");
