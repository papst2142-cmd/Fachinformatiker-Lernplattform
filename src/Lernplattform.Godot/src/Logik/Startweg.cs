using System.Text.Json.Nodes;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.66.2 (Weisung GU-39 Frage 2 = a): erzwungener Grafikweg nach einem Absturz beim Start. Stirbt der Godot-Teil beim
/// Start, bevor er irgendetwas in den Austausch-Ordner schreibt (Intel-Mac: Vulkan/MoltenVK bricht schon beim Anlegen der
/// Grafik ab), startet die App ihn genau einmal mit OpenGL ("Compatibility") neu und merkt sich das in
/// <c>&lt;Datenordner&gt;/godot/startweg.txt</c> (<see cref="Austausch.StartwegDatei"/>, schreibt nur die App). Gilt fuer
/// diese App-Version; danach gibt die App bei jedem Start die Argumente <see cref="Argumente"/> mit, und der Godot-Teil misst
/// Vulkan nicht mehr (<see cref="GrafikwegPlan.Planen"/> mit gesperrtem Vulkan). Nie in einer Schleife: steht der Startweg
/// schon, gibt es keinen zweiten Neustart. Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public sealed record Startweg(string Weg, string AppVersion, string Grund)
{
    /// <summary>Godot-Argumente (vor "--") fuer den OpenGL-Weg.</summary>
    public static readonly IReadOnlyList<string> OpenGlArgumente = ["--rendering-method", "gl_compatibility"];

    public string Json() => Austausch.Text(new JsonObject
    {
        ["format"] = Austausch.Format,
        ["weg"] = Weg,
        ["app_version"] = AppVersion,
        ["grund"] = Grund,
    });

    /// <summary>Liest den Startweg; null bei fehlender oder unlesbarer Datei oder anderem Format.</summary>
    public static Startweg? Lesen(string? text)
    {
        var o = Austausch.Objekt(text);
        return o is null || Austausch.Zahl(o, "format") != Austausch.Format ? null
            : new Startweg(Austausch.Txt(o, "weg"), Austausch.Txt(o, "app_version"), Austausch.Txt(o, "grund"));
    }

    /// <summary>Gilt der Startweg fuer diese App-Version (nach einem Update wird wieder normal gestartet und gemessen)?</summary>
    public static Startweg? Gueltig(Startweg? s, string appVersion) =>
        s is { Weg: GrafikwegStand.OpenGl } && s.AppVersion == appVersion ? s : null;

    /// <summary>Zusaetzliche Godot-Argumente fuer den Start (leer, wenn kein gueltiger Startweg erzwungen ist).</summary>
    public static IReadOnlyList<string> Argumente(Startweg? s, string appVersion) => Gueltig(s, appVersion) is null ? [] : OpenGlArgumente;

    /// <summary>Mit welchem Weg der Godot-Teil vermutlich abstuerzte: offene Messung, sonst gewaehlter Weg, sonst Vulkan
    /// (Vorgabe des Projekts "mobile").</summary>
    public static string AbsturzWeg(GrafikwegStand? stand) =>
        stand is { Laeuft.Length: > 0 } ? stand.Laeuft : stand is { Weg.Length: > 0 } ? stand.Weg : GrafikwegStand.Vulkan;

    /// <summary>Grund fuer Bericht und grafikweg.json.</summary>
    public static string GrundFuer(string weg) =>
        "Absturz: der Godot-Teil endete mit " + GrafikwegStand.Name(weg) + " beim Start ohne Rueckmeldung (die App startete ihn einmal mit OpenGL neu)";
}
