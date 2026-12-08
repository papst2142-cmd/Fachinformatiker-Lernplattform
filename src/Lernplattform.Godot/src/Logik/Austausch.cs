using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 1 (Weisung GP-31 B, Plan GP-14 Schritt 5): Austausch zwischen App und Godot-Teil nur ueber Dateien im Ordner
/// <c>&lt;Datenordner&gt;/godot/</c>, ein Schreiber je Datei: die App schreibt <see cref="UebergabeDatei"/> und die Marke
/// <see cref="NeuMessenDatei"/> und <see cref="WaechterDatei"/>, der Godot-Teil schreibt <see cref="RueckgabeDatei"/>,
/// <see cref="EndeDatei"/>, <see cref="GrafikwegDatei"/> und <see cref="LebtDatei"/>. Nichts davon liegt in lernplattform.db. Ohne Godot und ohne Avalonia (die Datei wird in
/// beide Projekte und in die Tests eingebunden), damit das Format nur an einer Stelle steht.
/// </summary>
public static class Austausch
{
    public const string Ordnername = "godot";
    public const string UebergabeDatei = "uebergabe.json";
    public const string RueckgabeDatei = "rueckgabe.json";
    public const string EndeDatei = "ende.txt";
    public const string GrafikwegDatei = "grafikweg.json";
    public const string NeuMessenDatei = "neu_messen";

    /// <summary>Zaehler des Godot-Teils waehrend einer Grafikweg-Messung (etwa 1 je Sekunde), fuer den <see cref="Waechter"/>.</summary>
    public const string LebtDatei = "lebt.txt";

    /// <summary>Grund, den der <see cref="Waechter"/> der App nach einem Haenger schreibt; der Godot-Teil liest ihn beim naechsten Start.</summary>
    public const string WaechterDatei = "waechter.txt";
    public const int Format = 1;

    /// <summary>Startzeile des Godot-Teils: <c>--austausch &lt;ordner&gt;</c>.</summary>
    public const string Schalter = "--austausch";

    /// <summary>Ordner des Austauschs im Datenordner der App.</summary>
    public static string Ordner(string datenordner) => Path.Combine(datenordner, Ordnername);

    /// <summary>Schreibt erst in eine Nebendatei und benennt dann um (nie eine halbe Datei fuer den Leser).</summary>
    public static void Schreiben(string pfad, string inhalt)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(pfad)!);
        var neu = pfad + ".neu";
        File.WriteAllText(neu, inhalt, new UTF8Encoding(false));
        File.Move(neu, pfad, true);
    }

    /// <summary>Liest eine Datei oder null, wenn sie fehlt oder nicht lesbar ist.</summary>
    public static string? Lesen(string pfad)
    {
        try
        {
            return File.Exists(pfad) ? File.ReadAllText(pfad) : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            return null;
        }
    }

    internal static string Text(JsonObject o) => o.ToJsonString(new JsonSerializerOptions { WriteIndented = true });

    internal static JsonObject? Objekt(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }
        try
        {
            return JsonNode.Parse(text) as JsonObject;
        }
        catch (JsonException)
        {
            return null;
        }
    }

    internal static string Txt(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<string>(out var s) ? s : "";

    internal static int Zahl(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<int>(out var i) ? i : 0;

    internal static double Kommazahl(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<double>(out var d) ? d : 0;
}

/// <summary>
/// Uebergabe der App an den Godot-Teil (vor jedem Start neu geschrieben): Grafikstufe der App, Datum aus <c>Festzeit</c>,
/// Geraet (PC/Handy) und App-Version (fuer die Messung des Grafikwegs nach einem Update).
/// </summary>
public sealed record Uebergabe(string Stufe, string Datum, string Geraet, string AppVersion)
{
    public static readonly string[] Stufen = ["niedrig", "mittel", "hoch"];

    /// <summary>GP-44 Frage 1 = b: Farben des Fortschrittsrings aus der Farbwelt der App ("#RRGGBB": accent, accent2,
    /// ring_bg). Leer = Standard-Farbwelt; dann stehen sie auch nicht in der Datei.</summary>
    public string RingA { get; init; } = "";
    public string RingB { get; init; } = "";
    public string RingGrund { get; init; } = "";

    public string Json()
    {
        var o = new JsonObject
        {
            ["format"] = Austausch.Format,
            ["stufe"] = Stufe,
            ["datum"] = Datum,
            ["geraet"] = Geraet,
            ["app_version"] = AppVersion,
        };
        if (RingA.Length > 0 || RingB.Length > 0 || RingGrund.Length > 0)
        {
            o["ring_a"] = RingA;
            o["ring_b"] = RingB;
            o["ring_grund"] = RingGrund;
        }
        return Austausch.Text(o);
    }

    /// <summary>Gueltige Farbe "#RRGGBB" oder "" (nie still eine falsche Farbe).</summary>
    public static string Farbe(string s) => s.Length == 7 && s[0] == '#' && s.Skip(1).All(Uri.IsHexDigit) ? s : "";

    /// <summary>Liest die Uebergabe; null bei fehlender Datei, anderem Format oder unbekannter Stufe (der Godot-Teil nimmt
    /// dann seine Vorgaben und sagt es im Protokoll, nie still).</summary>
    public static Uebergabe? Lesen(string? text)
    {
        var o = Austausch.Objekt(text);
        if (o is null || Austausch.Zahl(o, "format") != Austausch.Format)
        {
            return null;
        }
        var stufe = Austausch.Txt(o, "stufe");
        return Array.IndexOf(Stufen, stufe) < 0 ? null
            : new Uebergabe(stufe, Austausch.Txt(o, "datum"), Austausch.Txt(o, "geraet"), Austausch.Txt(o, "app_version"))
            {
                RingA = Farbe(Austausch.Txt(o, "ring_a")),
                RingB = Farbe(Austausch.Txt(o, "ring_b")),
                RingGrund = Farbe(Austausch.Txt(o, "ring_grund")),
            };
    }
}

/// <summary>
/// Rueckgabe des Godot-Teils an die App (am Ende jeder Runde): Grafikweg, Messwerte der Runde (Bilder/s Mitte und 95 %),
/// Ladezeit. Phase 1 schreibt keinen Spielstand zurueck.
/// </summary>
public sealed record Rueckgabe(string Weg, double LadenMs, double BilderJeS, double Mitte, double P95, string Hinweis)
{
    public string Json() => Austausch.Text(new JsonObject
    {
        ["format"] = Austausch.Format,
        ["weg"] = Weg,
        ["laden_ms"] = Math.Round(LadenMs, 1),
        ["bilder_je_s"] = Math.Round(BilderJeS, 1),
        ["bildabstand_mitte_ms"] = Math.Round(Mitte, 2),
        ["bildabstand_95_ms"] = Math.Round(P95, 2),
        ["hinweis"] = Hinweis,
    });

    public static Rueckgabe? Lesen(string? text)
    {
        var o = Austausch.Objekt(text);
        return o is null || Austausch.Zahl(o, "format") != Austausch.Format ? null
            : new Rueckgabe(Austausch.Txt(o, "weg"), Austausch.Kommazahl(o, "laden_ms"), Austausch.Kommazahl(o, "bilder_je_s"),
                Austausch.Kommazahl(o, "bildabstand_mitte_ms"), Austausch.Kommazahl(o, "bildabstand_95_ms"), Austausch.Txt(o, "hinweis"));
    }

    public static string Zahl(double d) => d.ToString("0.0", CultureInfo.InvariantCulture);
}
