using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotTeil;

/// <summary>Farbwelt, mit der die Lern-Oberflaeche in Godot startet (wie die drei Werte der App: Darstellung, Grundfarbe, Hintergrund).</summary>
public sealed record LernFarbwahl(string Darstellung, string Grundfarbe, string Hintergrund, string Quelle);

/// <summary>
/// Weisung EE-W11, Umbau U1 (Plan GU-79 Abschnitt 6 "Einstellungen"): das Godot-Programm liest die Einstellungen der Lernplattform
/// selbst aus dem Datenordner, damit es spaeter ohne die Avalonia-App startet. Heute laeuft es nur neben der App (nicht ausgeliefert).
/// Reihenfolge: (1) Uebergabe der App (<c>darstellung|grundfarbe|hintergrund</c>), (2) Schalter <c>--dunkel</c>/<c>--hell</c> der Proben,
/// (3) <c>einstellungen.json</c> im Datenordner, (4) wie bisher Hell mit Standardfarben.
/// Nur lesen: die Datei wird nie geschrieben, auch keine Kopie einer defekten Datei (das bleibt Sache von <see cref="Einstellungen"/>
/// in der App); geprueft wird mit denselben Regeln wie dort (<see cref="Einstellungen.Darstellung"/> usw.), ungueltige Werte = Vorgabe.
/// Reines C#, damit die Tests es pruefen.
/// </summary>
public static class LernEinstellungen
{
    public static LernFarbwahl Farbwahl(IReadOnlyCollection<string> args, string? uebergabe, string datenordner)
    {
        var t = uebergabe?.Split('|');
        if (t is { Length: 3 } && t.All(x => x.Length > 0))
        {
            return new(t[0], t[1], t[2], "app");
        }
        if (args.Contains("--dunkel") || args.Contains("--hell"))
        {
            return new(args.Contains("--dunkel") ? Farbwelt.Dunkel : Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund, "schalter");
        }
        if (Lesen(datenordner) is { } werte)
        {
            return new(Einstellungen.Darstellung(werte), Einstellungen.Grundfarbe(werte), Einstellungen.Hintergrund(werte), "datei");
        }
        return new(Farbwelt.Hell, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund, "vorgabe");
    }

    /// <summary>Inhalt von <c>einstellungen.json</c>; null, wenn die Datei fehlt, nicht lesbar ist oder kein Objekt enthaelt.</summary>
    internal static JsonObject? Lesen(string datenordner)
    {
        try
        {
            // Pfad von Einstellungen selbst (kein eigener Dateiname, ControllerTests.GodotSpiel_SchreibtEinstellungenNie); gelesen ohne Laden(),
            // das bei einer defekten Datei eine Kopie schreiben wuerde
            var pfad = new Einstellungen(datenordner).Pfad;
            return File.Exists(pfad) ? JsonNode.Parse(File.ReadAllBytes(pfad)) as JsonObject : null;
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException or ArgumentException)
        {
            return null;
        }
    }
}
