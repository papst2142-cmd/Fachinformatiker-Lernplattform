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

    /// <summary>Feste Hindernisse, die im Weg stehen; Tore, morsche Waende und morsche Boeden lassen sich oeffnen.</summary>
    public IReadOnlyList<Sperre> Sperren { get; init; } = [];

    public IReadOnlyList<Luefter> Luefter { get; init; } = [];
    public IReadOnlyList<GegnerAngabe> Gegner { get; init; } = [];
    public IReadOnlyList<Ding> Dinge { get; init; } = [];
    public IReadOnlyList<Zellen> Zellen { get; init; } = [];
    public IReadOnlyList<Spruch> Sprueche { get; init; } = [];
    public IReadOnlyList<Schild> Schilder { get; init; } = [];

    /// <summary>Waffen, die man schon mitbringt (Nummern aus <c>werte.json</c>).</summary>
    public IReadOnlyList<int> Waffen { get; init; } = [];

    /// <summary>Ping ist von Anfang an dabei.</summary>
    public bool Ping { get; init; }

    /// <summary>Hier kann die Figur schon rutschen und stampfen.</summary>
    public bool Rutschen { get; init; }
    public bool Stampfen { get; init; }

    public static Level Lesen(string json) => JsonSerializer.Deserialize<Level>(json, Json.Art) ?? throw new FormatException("Level ist leer");
}

public sealed record Boden(float Von, float Bis, float Y);

public sealed record Platte(float X, float Y, float Breite);

public sealed record Kisten(float X, float Y, int Breit, int Hoch);

public sealed record Luefter(float X, float Y, float Hoehe, float Halb, float Tempo);

/// <param name="Art">
/// <c>balken</c> bleibt immer; <c>tor</c> geht auf, wenn alle Sicherungen seiner <paramref name="Gruppe"/> aus sind; <c>wand</c> bricht nur durch eine
/// Waffe mit <see cref="Waffe.Bricht"/>; <c>boden</c> bricht nur durch Stampfen.
/// </param>
public sealed record Sperre(string Art, float Von, float Bis, float Unten, float Oben, string Gruppe = "");

/// <param name="Art"><c>krabbler</c>, <c>auge</c>, <c>mine</c> oder <c>sicherung</c> (die letzten beiden stehen fest bei <paramref name="Von"/>).</param>
/// <param name="Schiesst">false = noch ohne Strom in den Kanonen.</param>
/// <param name="Hoch">Krabbler schießt in Kopfhoehe: darunter durchrutschen.</param>
/// <param name="Jagt">Krabbler wartet am Ende seiner Strecke und laeuft auf die Figur zu, sobald er sie sieht (auch in eine Mine).</param>
/// <param name="Gruppe">Welches Tor diese Sicherung haelt.</param>
/// <param name="Salve">So viele Schuesse gibt er nach einer Ankuendigung kurz hintereinander ab.</param>
public sealed record GegnerAngabe(string Art, float Von, float Bis, float Y, bool Schiesst = true, bool Hoch = false, bool Jagt = false, string Gruppe = "", int Salve = 1);

/// <param name="Art"><c>pult</c>, <c>schalter</c> (Ziel), <c>ping</c>, <c>waffe</c>, <c>karte</c>, <c>truhe</c>.</param>
/// <param name="Nr">Welche Waffe hier liegt.</param>
public sealed record Ding(string Art, float X, float Y, int Nr = 0);

public sealed record Zellen(float X, float Y, int Anzahl, float Dx = 1, float Dy = 0);

/// <param name="Tasten">Aufgaben aus <c>ArkadeBelegung</c>, deren Tasten daneben stehen.</param>
public sealed record SchildZeile(string Text, string[]? Tasten = null, string Klein = "");

/// <summary>Tafel im Hintergrund mit Hinweisen zur Steuerung; <c>Y</c> = Boden, auf dem sie steht.</summary>
/// <param name="Nach">Der Bildschirm bleibt dunkel, bis das naechste Ding dieser Art (z. B. <c>karte</c>) eingesammelt ist.</param>
public sealed record Schild(float X, float Y, SchildZeile[] Zeilen, float Breite = 4.6f, string Nach = "");

/// <summary>Ein kurzer Satz, der beim Vorbeilaufen (<c>X</c>) oder nach einem Ereignis (<c>Nach</c>, z. B. <c>pult1</c>) kommt.</summary>
/// <param name="Holo">Hier (x) steht der Sprecher so lange als Hologramm; null = nur Text.</param>
public sealed record Spruch(string Wer, string Text, float Dauer, float? X = null, string Nach = "", float? Holo = null);
