using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotTeil;

/// <summary>Farbwelt, mit der die Lern-Oberflaeche in Godot startet (wie die drei Werte der App: Darstellung, Grundfarbe, Hintergrund).</summary>
public sealed record LernFarbwahl(string Darstellung, string Grundfarbe, string Hintergrund, string Quelle);

/// <summary>Schriftstufe, mit der die Lern-Oberflaeche in Godot startet (Wert wie die Option "Schriftgroesse" der App, Faktor wie Zustand.SchriftFaktor).</summary>
public sealed record LernSchriftwahl(string Stufe, double Faktor, string Quelle);

/// <summary>
/// Weisung EE-W11, Umbau U1 (Plan GU-79 Abschnitt 6 "Einstellungen"): das Godot-Programm liest die Einstellungen der Lernplattform
/// selbst aus dem Datenordner, damit es spaeter ohne die Avalonia-App startet. Heute laeuft es nur neben der App (nicht ausgeliefert).
/// Reihenfolge: (1) Uebergabe der App (<c>darstellung|grundfarbe|hintergrund</c>), (2) Schalter <c>--dunkel</c>/<c>--hell</c> der Proben,
/// (3) <c>einstellungen.json</c> im Datenordner, (4) die Vorgaben der App (<see cref="Einstellungen"/>: Dunkel mit Standardfarben;
/// EE-W49 A 1.68.2: vorher Hell, das Godot-Programm ist seit A 1.68.0 das einzige Programm, ein neues Geraet sah hell statt wie die App dunkel).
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
        var vorgabe = new JsonObject();
        return new(Einstellungen.Darstellung(vorgabe), Einstellungen.Grundfarbe(vorgabe), Einstellungen.Hintergrund(vorgabe), "vorgabe");
    }

    /// <summary>
    /// EE-W11 U1 (Schriftgroesse aus den Einstellungen): (1) Schalter <c>--schrift &lt;stufe&gt;</c> der Proben (nur gueltige Stufen der App),
    /// (2) <c>einstellungen.json</c> im Datenordner, gleich geprueft wie in der App (<see cref="Einstellungen.Schriftgroesse"/>),
    /// (3) Stufe "normal". Die App uebergibt keine Schrift: die Datei ist dieselbe, die die App schreibt.
    /// </summary>
    public static LernSchriftwahl Schriftwahl(IReadOnlyList<string> args, string datenordner)
    {
        var i = args.ToList().IndexOf("--schrift");
        if (i >= 0 && i + 1 < args.Count && Einstellungen.Schriftgroessen.Contains(args[i + 1]))
        {
            return new(args[i + 1], TafelModell.TafelSitzung.SchriftFaktor(args[i + 1]), "schalter");
        }
        if (Lesen(datenordner) is { } werte)
        {
            var stufe = Einstellungen.Schriftgroesse(werte);
            return new(stufe, TafelModell.TafelSitzung.SchriftFaktor(stufe), "datei");
        }
        return new(Einstellungen.SchriftNormal, 1.0, "vorgabe");
    }

    /// <summary>Ueberschriften wachsen nur bis zu dieser Groesse mit (wie Schrift.Hoechstens der App: Gross 18, Titel 22, Banner 26, Zahl 30).</summary>
    public static readonly IReadOnlyDictionary<int, int> Hoechstens = new Dictionary<int, int> { [18] = 28, [22] = 30, [26] = 32, [30] = 36 };

    /// <summary>
    /// Schriftgroesse bei Faktor <paramref name="faktor"/> wie Schrift.Anwenden der App (Groesse x Faktor; die vier Ueberschrift-Stufen
    /// hoechstens bis <see cref="Hoechstens"/>, nie kleiner als bei Normal). Godot nimmt nur ganze Punkte: gerundet (bewusst anders:
    /// die App setzt z. B. 14 x 1,15 = 16,1, Godot 16). Bei Faktor 1 genau die Grundgroesse, also unveraendert wie bisher.
    /// </summary>
    public static int Groesse(int basis, double faktor)
    {
        var genau = Hoechstens.TryGetValue(basis, out var grenze) ? Math.Max(basis, Math.Min(grenze, basis * faktor)) : basis * faktor;
        return (int)Math.Round(genau, MidpointRounding.AwayFromZero);
    }

    /// <summary>Mass, das in der App mit der Schrift mitwaechst (Knopfhoehe 46, Symbole; App: basis x Faktor), auf ganze Punkte gerundet.</summary>
    public static int Mitwachsen(int basis, double faktor) => (int)Math.Round(basis * faktor, MidpointRounding.AwayFromZero);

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
