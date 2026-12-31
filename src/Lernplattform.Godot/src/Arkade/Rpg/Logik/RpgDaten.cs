using System.Numerics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Lernplattform.GodotTeil.Arkade.Rpg;

/// <summary>
/// Arkade-Prototyp „Laternenwacht“ (Weisung ARK-1, Konzept Abschnitt 3 und 4): alle Zahlen kommen aus dem Paket (<c>zahlen.json</c>),
/// die Regeln in <see cref="RpgWelt"/> kennen nur die Namen. Fehlt ein Wert oder ist er unsinnig, lehnt <see cref="Lesen"/> ab.
/// </summary>
public sealed record RpgZahlen
{
    public required HeldZahlen Held { get; init; }
    public required FunkenZahlen Funken { get; init; }
    public required LaternenZahlen Laterne { get; init; }
    public required KriegerZahlen Krieger { get; init; }
    public required GegnerZahlen Aschling { get; init; }
    public required GegnerZahlen Seelenfresser { get; init; }

    /// <summary>Wie weit der Held eine liegende Seele anzieht und ab wann er sie hat (m).</summary>
    public required float SeeleAnziehen { get; init; }
    public required float SeeleNehmen { get; init; }

    private static readonly JsonSerializerOptions Regeln = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
    };

    public static RpgZahlen Lesen(string json)
    {
        var z = JsonSerializer.Deserialize<RpgZahlen>(json, Regeln) ?? throw new FormatException("zahlen.json ist leer");
        z.Pruefen();
        return z;
    }

    private void Pruefen()
    {
        Positiv(Held.Leben, "held.leben");
        Positiv(Held.Tempo, "held.tempo");
        Positiv(Held.SeelenGrenze, "held.seelen_grenze");
        Positiv(Funken.Alle, "funken.alle");
        Positiv(Krieger.Hoechstens, "krieger.hoechstens");
        Positiv(SeeleNehmen, "seele_nehmen");
        Mindestens(Held.Platz, Held.Radius, "held.platz");
        Mindestens(Krieger.Platz, Krieger.Radius, "krieger.platz");
        Mindestens(Aschling.Platz, Aschling.Radius, "aschling.platz");
        Mindestens(Seelenfresser.Platz, Seelenfresser.Radius, "seelenfresser.platz");
        foreach (var (g, n) in new[] { (Aschling, "aschling"), (Seelenfresser, "seelenfresser") })
        {
            Positiv(g.Leben, n + ".leben");
            Positiv(g.Tempo, n + ".tempo");
            Positiv(g.SchlagAlle, n + ".schlag_alle");
        }
        if (Held.SeelenStart < 0 || Held.SeelenStart > Held.SeelenGrenze) { throw new FormatException("held.seelen_start liegt nicht zwischen 0 und der Grenze"); }

        static void Mindestens(float wert, float radius, string name)
        {
            if (!(wert >= radius)) { throw new FormatException(name + " muss mindestens so gross wie der Radius sein"); }
        }

        static void Positiv(float wert, string name)
        {
            if (!(wert > 0)) { throw new FormatException(name + " muss groesser als 0 sein"); }
        }
    }
}

/// <param name="Radius">Halbe Breite gegen Mauern und fuer Treffer (m).</param>
/// <param name="Platz">So viel Platz haelt die Figur zu anderen Figuren, samt Armen und Beinen (m).</param>
public sealed record HeldZahlen(float Leben, float Tempo, float Radius, float Platz, int SeelenStart, int SeelenGrenze, float AusweichWeg, float AusweichDauer, float AusweichPause, float SchutzNachTreffer);

/// <param name="AutoWinkel">Auto-Aim auf Touch: Gegner bis zu diesem Winkel neben der Blickrichtung (Grad).</param>
public sealed record FunkenZahlen(float Schaden, float Alle, float Tempo, float Reichweite, float Radius, float AutoWinkel);

public sealed record LaternenZahlen(int Seelen, float Heilt);

public sealed record KriegerZahlen(int Seelen, int Hoechstens, float Leben, float Tempo, float Radius, float Platz, float Schaden, float SchlagAlle, float SchlagVorlauf, float SchlagWeite, float Aufstehen);

/// <param name="SchlagVorlauf">So lange holt der Daemon sichtbar aus, bevor der Schlag trifft (s).</param>
/// <param name="Fressen">Dauer, bis eine liegende Seele gefressen ist (0 = frisst keine).</param>
/// <param name="SchwachGegen">Element, das doppelt trifft ("" = keins; Elemente kommen erst mit dem Magie-Weg).</param>
public sealed record GegnerZahlen(float Leben, float Tempo, float Radius, float Platz, float Schaden, float SchlagAlle, float SchlagVorlauf, float SchlagWeite, float Fressen, int Punkte, string SchwachGegen, string StarkGegen);

/// <summary>Ein Raum aus dem Paket: Karte als Text (ein Zeichen = 1 m), dazu die Wellen.</summary>
public sealed class RpgRaum
{
    public const char Wand = '#', Saeule = 'S', Grab = 'G', Schutt = 'x', Fackel = 'F', Start = 'H', Riss = 'R', Boden = '.';

    /// <summary>Was fest im Weg steht. Riss (Eintritt der Daemonen), Start und Boden sind frei.</summary>
    private const string Fest = "#SGxF";

    private readonly string[] _zeilen;

    public required string Name { get; init; }
    public int Breite { get; }
    public int Hoehe { get; }
    public Vector2 HeldStart { get; }
    public IReadOnlyList<Vector2> Risse { get; }
    public required IReadOnlyList<Welle> Wellen { get; init; }

    /// <summary>Pause vor jeder Welle (s).</summary>
    public required float WellenPause { get; init; }

    /// <summary>Steintafel mit der Steuerung im Boden: Mitte und Breite in m, oder null. Sie liegt flach und ist kein Hindernis.</summary>
    public (Vector2 Ort, float Breite)? Tafel { get; private init; }

    private RpgRaum(string[] zeilen)
    {
        _zeilen = zeilen;
        Hoehe = zeilen.Length;
        Breite = Hoehe == 0 ? 0 : zeilen[0].Length;
        if (Breite < 3 || Hoehe < 3 || zeilen.Any(z => z.Length != Breite)) { throw new FormatException("Karte: alle Zeilen muessen gleich lang sein (mindestens 3 x 3)"); }
        var risse = new List<Vector2>();
        var start = new List<Vector2>();
        for (var y = 0; y < Hoehe; y++)
        {
            for (var x = 0; x < Breite; x++)
            {
                var c = zeilen[y][x];
                if (!Fest.Contains(c) && c is not (Start or Riss or Boden)) { throw new FormatException($"Karte: unbekanntes Zeichen '{c}' in Zeile {y + 1}, Spalte {x + 1}"); }
                if ((x == 0 || y == 0 || x == Breite - 1 || y == Hoehe - 1) && c != Wand) { throw new FormatException($"Karte: der Rand ist offen in Zeile {y + 1}, Spalte {x + 1}"); }
                if (c == Riss) { risse.Add(Mitte(x, y)); }
                if (c == Start) { start.Add(Mitte(x, y)); }
            }
        }
        if (start.Count != 1) { throw new FormatException("Karte: genau ein Startplatz H noetig"); }
        if (risse.Count == 0) { throw new FormatException("Karte: mindestens ein Riss R noetig"); }
        HeldStart = start[0];
        Risse = risse;
    }

    public char Zeichen(int x, int y) => x < 0 || y < 0 || x >= Breite || y >= Hoehe ? Wand : _zeilen[y][x];

    public bool Frei(int x, int y) => !Fest.Contains(Zeichen(x, y));

    public static Vector2 Mitte(int x, int y) => new(x + 0.5f, y + 0.5f);

    /// <summary>Freie Felder, die man vom Start aus nicht erreicht (leer = Raum in Ordnung).</summary>
    public IReadOnlyList<(int X, int Y)> Unerreichbar()
    {
        var da = new bool[Breite, Hoehe];
        var offen = new Queue<(int X, int Y)>();
        offen.Enqueue(((int)HeldStart.X, (int)HeldStart.Y));
        da[(int)HeldStart.X, (int)HeldStart.Y] = true;
        while (offen.TryDequeue(out var p))
        {
            foreach (var (nx, ny) in new[] { (p.X + 1, p.Y), (p.X - 1, p.Y), (p.X, p.Y + 1), (p.X, p.Y - 1) })
            {
                if (Frei(nx, ny) && !da[nx, ny]) { da[nx, ny] = true; offen.Enqueue((nx, ny)); }
            }
        }
        return [.. from y in Enumerable.Range(0, Hoehe) from x in Enumerable.Range(0, Breite) where Frei(x, y) && !da[x, y] select (x, y)];
    }

    /// <summary>Kreis an festen Feldern und am Rand aus dem Weg schieben.</summary>
    public Vector2 Schieben(Vector2 p, float r)
    {
        for (var runde = 0; runde < 2; runde++)
        {
            for (var y = (int)MathF.Floor(p.Y - r); y <= (int)MathF.Floor(p.Y + r); y++)
            {
                for (var x = (int)MathF.Floor(p.X - r); x <= (int)MathF.Floor(p.X + r); x++)
                {
                    if (Frei(x, y)) { continue; }
                    var nah = new Vector2(Math.Clamp(p.X, x, x + 1), Math.Clamp(p.Y, y, y + 1));
                    var weg = p - nah;
                    var d = weg.Length();
                    if (d >= r) { continue; }
                    // Mitte im Feld (nur bei sehr grossen Schritten): zur naechsten Kante hinaus
                    if (d < 1e-4f) { p = AusFeld(p, x, y, r); }
                    else { p = nah + (weg / d * r); }
                }
            }
        }
        return p;
    }

    private Vector2 AusFeld(Vector2 p, int x, int y, float r)
    {
        var wege = new List<(float Weg, Vector2 Ziel)>();
        if (Frei(x - 1, y)) { wege.Add((p.X - x, new(x - r, p.Y))); }
        if (Frei(x + 1, y)) { wege.Add((x + 1 - p.X, new(x + 1 + r, p.Y))); }
        if (Frei(x, y - 1)) { wege.Add((p.Y - y, new(p.X, y - r))); }
        if (Frei(x, y + 1)) { wege.Add((y + 1 - p.Y, new(p.X, y + 1 + r))); }
        return wege.Count == 0 ? HeldStart : wege.MinBy(w => w.Weg).Ziel;
    }

    /// <summary>Freie Sicht zwischen zwei Punkten (Schritte von 10 cm).</summary>
    public bool Sicht(Vector2 a, Vector2 b, float r = 0f)
    {
        var weg = b - a;
        var n = Math.Max(1, (int)MathF.Ceiling(weg.Length() / 0.1f));
        var quer = weg.LengthSquared() < 1e-6f ? Vector2.Zero : Vector2.Normalize(new Vector2(-weg.Y, weg.X)) * r;
        for (var i = 0; i <= n; i++)
        {
            var p = a + (weg * i / n);
            if (!FreiBei(p + quer) || !FreiBei(p - quer)) { return false; }
        }
        return true;
    }

    public bool FreiBei(Vector2 p) => Frei((int)MathF.Floor(p.X), (int)MathF.Floor(p.Y));

    private sealed record Datei(string Name, float WellenPause, string[] Karte, WelleDatei[] Wellen, TafelDatei? Tafel = null);

    private sealed record TafelDatei(float X, float Y, float Breite);

    private sealed record WelleDatei(int Aschlinge, int Seelenfresser);

    public static RpgRaum Lesen(string json)
    {
        var d = JsonSerializer.Deserialize<Datei>(json, new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower, UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow })
            ?? throw new FormatException("Raumdatei ist leer");
        if (d.Wellen is not { Length: > 0 } || d.Wellen.Any(w => w.Aschlinge + w.Seelenfresser <= 0 || w.Aschlinge < 0 || w.Seelenfresser < 0)) { throw new FormatException("Raum ohne gueltige Wellen"); }
        var r = new RpgRaum(d.Karte ?? []) { Name = d.Name, WellenPause = d.WellenPause, Wellen = [.. d.Wellen.Select(w => new Welle(w.Aschlinge, w.Seelenfresser))], Tafel = d.Tafel is { } t ? (new Vector2(t.X, t.Y), t.Breite) : null };
        if (r.Tafel is { } tafel && !(tafel.Breite > 0 && r.FreiBei(tafel.Ort))) { throw new FormatException("Tafel: braucht eine Breite und einen freien Platz"); }
        if (r.Unerreichbar() is { Count: > 0 } u) { throw new FormatException($"Karte: {u.Count} freie Felder sind nicht erreichbar, das erste in Zeile {u[0].Y + 1}, Spalte {u[0].X + 1}"); }
        return r;
    }
}

public sealed record Welle(int Aschlinge, int Seelenfresser);
