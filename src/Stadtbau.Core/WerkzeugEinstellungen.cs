using System.Text;
using System.Text.Json.Nodes;

namespace Stadtbau.Core;

/// <summary>
/// Patch S 0.5.1 (Weisung P12-37 Punkt 2): Einstellungen des Werkzeugs in <c>einstellungen.json</c> im Werkzeugordner
/// ("vollbild", seit S 0.9.1 "raster_zeigen" im Gebaeude-Editor, Weisung P12-52, seit S 0.17.0 "gruppe_links", seit S 0.25.1 "vollbild_bildschirm", seit S 0.27.0 "ebenen_aus", seit S 0.82.0 "ansicht"). Unbekannte Schluessel bleiben beim Schreiben erhalten. Fehlt die Datei oder ist sie kaputt,
/// gilt die Vorgabe (kein Vollbild); eine kaputte Datei wird nie still ueberschrieben.
/// </summary>
public static class WerkzeugEinstellungen
{
    public static string Datei(Werkzeugordner o) => Path.Combine(o.Wurzel, "einstellungen.json");

    private static JsonObject? Lesen(Werkzeugordner o, out bool kaputt)
    {
        kaputt = false;
        try
        {
            if (!File.Exists(Datei(o)))
            {
                return null;
            }
            if (JsonNode.Parse(File.ReadAllText(Datei(o), Encoding.UTF8)) is JsonObject obj)
            {
                return obj;
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.Text.Json.JsonException)
        {
        }
        kaputt = true;
        return null;
    }

    /// <summary>Vollbild beim Start? (nur der Wert true zaehlt)</summary>
    public static bool Vollbild(Werkzeugordner o) =>
        Lesen(o, out _) is { } obj && obj["vollbild"] is JsonValue v && v.TryGetValue<bool>(out var an) && an;

    /// <summary>Vollbild merken. Wirft IOException, wenn die Datei kaputt ist oder nicht geschrieben werden kann.</summary>
    public static void VollbildSetzen(Werkzeugordner o, bool an) => Setzen(o, "vollbild", an);

    /// <summary>Weisung P12-52 (Wunsch Nico): Raster im Gebaeude-Editor zeigen? Vorgabe an; nur der Wert false blendet aus.</summary>
    public static bool RasterZeigen(Werkzeugordner o) =>
        !(Lesen(o, out _) is { } obj && obj["raster_zeigen"] is JsonValue v && v.TryGetValue<bool>(out var an) && !an);

    /// <summary>Raster zeigen merken (Fehler wie <see cref="VollbildSetzen"/>).</summary>
    public static void RasterZeigenSetzen(Werkzeugordner o, bool an) => Setzen(o, "raster_zeigen", an);

    /// <summary>Schluessel der offenen Gruppe links (Welle Q).</summary>
    public const string GruppeSchluessel = "gruppe_links";

    /// <summary>
    /// Welle Q (Weisung P12-76 Punkt 6): welche Gruppe links in „Stadt von oben“ offen ist (Kennung der Gruppe). Fehlt der
    /// Wert, ist er kein Text oder kennt das Werkzeug die Gruppe nicht: <paramref name="vorgabe"/>. Leerer Text = alle zu.
    /// </summary>
    public static string OffeneGruppe(Werkzeugordner o, IReadOnlyCollection<string> bekannt, string vorgabe) =>
        Lesen(o, out _) is { } obj && obj[GruppeSchluessel] is JsonValue v && v.TryGetValue<string>(out var g) && (g.Length == 0 || bekannt.Contains(g)) ? g : vorgabe;

    /// <summary>Offene Gruppe merken (Fehler wie <see cref="VollbildSetzen"/>).</summary>
    public static void OffeneGruppeSetzen(Werkzeugordner o, string gruppe) => Setzen(o, GruppeSchluessel, JsonValue.Create(gruppe));

    /// <summary>S 0.25.1 (Sammelliste 252): gemerkter Bildschirm fuer das Vollbild (null = Bildschirm des Fensters).</summary>
    public static Lernplattform.Core.Spiel.Ton.Bildschirm? VollbildBildschirm(Werkzeugordner o) =>
        Lesen(o, out _) is { } obj ? Lernplattform.Core.Spiel.Ton.VollbildBildschirm.Lesen(obj) : null;

    /// <summary>Bildschirm fuer das Vollbild merken (null = Schluessel weg; Fehler wie <see cref="VollbildSetzen"/>).</summary>
    public static void VollbildBildschirmSetzen(Werkzeugordner o, Lernplattform.Core.Spiel.Ton.Bildschirm? b) =>
        Aendern(o, obj => Lernplattform.Core.Spiel.Ton.VollbildBildschirm.Wert(obj, b));

    /// <summary>
    /// S 0.27.0 (Weisung P12-118): ausgeblendete Ebenen der Draufsicht (Schluessel <see cref="Ebenen.Schluessel"/>, Liste der
    /// Kennungen). Fehlt der Wert oder ist er keine Liste: keine (alles zu sehen); unbekannte Kennungen zaehlen nicht.
    /// </summary>
    public static IReadOnlySet<Ebene> EbenenAus(Werkzeugordner o)
    {
        var aus = new HashSet<Ebene>();
        if (Lesen(o, out _) is { } obj && obj[Ebenen.Schluessel] is JsonArray liste)
        {
            foreach (var w in liste)
            {
                if (w is JsonValue v && v.TryGetValue<string>(out var k) && Ebenen.Aus(k) is { } e)
                {
                    aus.Add(e);
                }
            }
        }
        return aus;
    }

    /// <summary>Ausgeblendete Ebenen merken (Reihenfolge der Liste; Fehler wie <see cref="VollbildSetzen"/>).</summary>
    public static void EbenenAusSetzen(Werkzeugordner o, IEnumerable<Ebene> aus)
    {
        var menge = aus.ToHashSet();
        Aendern(o, obj => obj[Ebenen.Schluessel] = new JsonArray([.. Ebenen.Alle.Where(menge.Contains).Select(e => (JsonNode?)JsonValue.Create(Ebenen.Kennung(e)))]));
    }

    /// <summary>S 0.82.0 (Weisung P12-959, W1): Schluessel der Wahl "Ansicht: bisher / Godot (Test)"; Wert "godot", fehlt = bisher.</summary>
    public const string AnsichtSchluessel = "ansicht";

    /// <summary>S 0.82.0: "Ansicht: Godot (Test)" gewaehlt? (nur der Text "godot" zaehlt; fehlt oder anderes = bisher)</summary>
    public static bool AnsichtGodot(Werkzeugordner o) =>
        Lesen(o, out _) is { } obj && obj[AnsichtSchluessel] is JsonValue v && v.TryGetValue<string>(out var w) && w == "godot";

    /// <summary>Wahl merken: Godot = "godot", bisher = Schluessel weg (Fehler wie <see cref="VollbildSetzen"/>).</summary>
    public static void AnsichtGodotSetzen(Werkzeugordner o, bool godot) => Aendern(o, obj =>
    {
        if (godot)
        {
            obj[AnsichtSchluessel] = "godot";
        }
        else
        {
            obj.Remove(AnsichtSchluessel);
        }
    });

    private static void Setzen(Werkzeugordner o, string schluessel, bool an) => Setzen(o, schluessel, JsonValue.Create(an));

    private static void Setzen(Werkzeugordner o, string schluessel, JsonNode wert) => Aendern(o, obj => obj[schluessel] = wert);

    private static void Aendern(Werkzeugordner o, Action<JsonObject> aendern)
    {
        var obj = Lesen(o, out var kaputt);
        if (kaputt)
        {
            throw new IOException("einstellungen.json ist nicht lesbar");
        }
        obj ??= [];
        aendern(obj);
        Werkzeugordner.SicherSchreiben(Datei(o), Encoding.UTF8.GetBytes(obj.ToJsonString(new System.Text.Json.JsonSerializerOptions { WriteIndented = true }) + "\n"));
    }
}
