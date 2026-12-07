using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle G5a (A 1.50.0 / S 0.77.0, Weisungen P12-576 c und P12-594): Texturwahl aus dem Werkzeug, im Spiel 1:1.
/// <list type="bullet">
/// <item>Haus: <c>stadtdaten.texturen</c> <c>{Kennung: {wand, dach}}</c>, Kennung wie bei <c>stadtdaten.farben</c> (Ort oder
/// Modellname eines Gebaeudes ohne Ort). <c>wand</c> = Kennung einer Wandtextur oder <see cref="WandFarbe"/> (keine Textur, die
/// Farbe des Hauses zaehlt); <c>dach</c> = Kennung eines Dachziegels fuer schraege Dachflaechen. Ohne Eintrag gilt die Vorgabe
/// (<see cref="WandSchicht"/>, Daecher ohne Textur, seit A 1.50.0 auch Flachdaecher).</item>
/// <item>Raum: Feld <c>bodentextur</c> eines Raums oder Flurs = Kennung einer Textur der Bodenart (<see cref="InnenSchicht"/>).</item>
/// </list>
/// Eine Datei mit einem dieser Felder bekommt die Formatnummer 6 (<c>.fistadt</c>) bzw. 8 (<c>.fisbau</c>); jede andere bleibt
/// bitgleich.
/// </summary>
public static partial class Texturen
{
    /// <summary>Schluessel in <c>stadtdaten</c>.</summary>
    public const string Schluessel = "texturen";

    /// <summary>Feld eines Raums oder Flurs.</summary>
    public const string BodenFeld = "bodentextur";

    /// <summary>Die zwei Teile eines Hauses in fester Reihenfolge.</summary>
    public static readonly string[] HausTeile = ["wand", "dach"];

    /// <summary>Wert von <c>wand</c>: keine Textur, die Farbe des Hauses zaehlt (Weisung P12-576 c „Textur/Farbe“).</summary>
    public const string WandFarbe = "farbe";

    /// <summary>Art der Texturen eines Teils (wand: Wandtexturen, dach: Dachziegel).</summary>
    public static string ArtVon(string teil) => teil == "dach" ? "ziegel" : "wand";

    /// <summary>Kennungen einer Art in fester Reihenfolge.</summary>
    public static IReadOnlyList<string> VonArt(string art) => [.. Alle.Where(t => t.Art == art).Select(t => t.Kennung)];

    /// <summary>Art der Textur zu einer Bodenart innen (parkett = holz, teppichboden = teppich ...); null = keine Textur.</summary>
    public static string? BodenArt(string? boden) => boden switch
    {
        "fliesen" => "fliesen",
        "parkett" => "holz",
        // „teppich“ schrieb das Werkzeug bis S 0.76.0 (das Spiel kennt „teppichboden“); beides ist Teppich
        "teppichboden" or "teppich" => "teppich",
        "beton" => "beton",
        _ => null,
    };

    /// <summary>Gueltiger Wert eines Hausteils?</summary>
    public static bool HausWertGueltig(string teil, object? wert) =>
        wert is string s && HausTeile.Contains(teil) && ((teil == "wand" && s == WandFarbe) || VonArt(ArtVon(teil)).Contains(AlteNamen.GetValueOrDefault(s, s)));

    /// <summary>Gueltige Bodentextur (irgendeine Textur einer Bodenart innen)?</summary>
    public static bool BodenWertGueltig(object? wert) =>
        wert is string s && Alle.Any(t => t.Kennung == s && t.Art is "fliesen" or "holz" or "teppich" or "beton");

    /// <summary>
    /// Wahl je Haus aus <c>stadtdaten.texturen</c>: Kennung -&gt; (Wand, Ziegel). Wand: Schicht, -1 = <see cref="WandFarbe"/>,
    /// null = Vorgabe; Ziegel: Schicht oder -1. Ungueltige Werte zaehlen nicht (die Pruefung meldet sie rot).
    /// </summary>
    public static Dictionary<string, (int? Wand, int Ziegel)> HausWahl(PyObjekt? stadtdaten)
    {
        var ergebnis = new Dictionary<string, (int?, int)>(StringComparer.Ordinal);
        if (stadtdaten is null || Get(stadtdaten, Schluessel) is not PyObjekt alle)
        {
            return ergebnis;
        }
        foreach (var (kennung, wert) in alle)
        {
            if (wert is not PyObjekt teile)
            {
                continue;
            }
            int? wand = Get(teile, "wand") is var w && HausWertGueltig("wand", w) ? ((string)w! == WandFarbe ? -1 : Schicht((string)w!)) : null;
            var ziegel = Get(teile, "dach") is var d && HausWertGueltig("dach", d) ? Schicht((string)d!) : -1;
            if (wand is not null || ziegel >= 0)
            {
                ergebnis[kennung] = (wand, ziegel);
            }
        }
        return ergebnis;
    }

    /// <summary>Kennung eines Hauses der Szene fuer <c>stadtdaten.farben</c> und <c>stadtdaten.texturen</c> (ohne „#Nummer“).</summary>
    public static string HausKennung(string hausId) => hausId.Contains('#', StringComparison.Ordinal) ? hausId[..hausId.LastIndexOf('#')] : hausId;

    /// <summary>Wand- und Ziegelschicht eines Hauses (Wahl, sonst Vorgabe; Wand -1 = keine Textur).</summary>
    public static (int Wand, int Ziegel) FuerHaus(IReadOnlyDictionary<string, (int? Wand, int Ziegel)> wahl, string hausId)
    {
        var vorgabe = WandSchicht(hausId.Split('#')[0]);
        return wahl.TryGetValue(HausKennung(hausId), out var w) ? (w.Wand ?? vorgabe, w.Ziegel) : (vorgabe, -1);
    }

    /// <summary>Hat eine Stadt (stadtdaten und Innenraeume) eine Texturwahl aus dem Werkzeug? Dann Formatnummer 6.</summary>
    public static bool HatWahl(PyObjekt? stadtdaten, object? innenraeume) =>
        (stadtdaten is not null && Py.Hat(stadtdaten, Schluessel)) || HatBodenFeld(stadtdaten) || HatBodenFeld(innenraeume);

    /// <summary>Steht irgendwo unter <paramref name="wert"/> ein Feld <see cref="BodenFeld"/>?</summary>
    public static bool HatBodenFeld(object? wert) => wert switch
    {
        PyObjekt o => o.Any(p => p.Key == BodenFeld || HatBodenFeld(p.Value)),
        List<object?> l => l.Any(HatBodenFeld),
        _ => false,
    };

    /// <summary>Anzeigenamen fuer das Werkzeug (Kennung bleibt in Klammern sichtbar, damit Nico sie im Entwurf wiederfindet).</summary>
    private static readonly Dictionary<string, string> Namen = new(StringComparer.Ordinal)
    {
        ["acg_Plaster003"] = "Rauputz",
        ["ph_plastered_wall"] = "Putz hell",
        ["acg_Plaster001"] = "Putz weiß",
        ["ph_red_brick"] = "Ziegel rot",
        ["ph_red_brick_03"] = "Ziegel dunkel",
        ["acg_Bricks060"] = "Ziegel hell",
        ["ph_concrete_wall_008"] = "Beton beige",
        ["acg_Concrete034"] = "Beton hell",
        ["acg_Concrete031"] = "Beton dunkel",
        ["acg_RoofingTiles006"] = "Dachziegel rotbraun",
        ["acg_RoofingTiles008"] = "Dachziegel dunkelbraun",
        ["ph_clay_roof_tiles_02"] = "Tonziegel rot",
        ["ph_clay_roof_tiles_03"] = "Tonziegel orange",
        ["ph_grey_roof_tiles_02"] = "Dachziegel grau",
        ["ph_roof_09"] = "Dachschindeln braun",
        ["ph_laminate_floor_02"] = "Laminat",
        ["acg_WoodFloor051"] = "Holzdielen",
        ["ph_floor_tiles_04"] = "Fliesen sandfarben",
        ["ph_tiled_floor_001"] = "Fliesen braun",
        ["acg_Tiles107"] = "Fliesen hellgrau",
        ["acg_Carpet012"] = "Teppich dunkelgrau",
        ["acg_Carpet006"] = "Teppich dunkelblau",
        ["acg_Carpet014"] = "Teppich hellgrau",
        ["ph_concrete_floor_worn_001"] = "Estrich",
    };

    /// <summary>Anzeigename einer Textur: Name und Kennung, z. B. „Teppich blau gemustert (Carpet006)“.</summary>
    public static string Name(string kennung)
    {
        var kurz = kennung.StartsWith("ph_", StringComparison.Ordinal) || kennung.StartsWith("acg_", StringComparison.Ordinal) ? kennung[(kennung.IndexOf('_') + 1)..] : kennung;
        return Namen.TryGetValue(kennung, out var n) ? n + " (" + kurz + ")" : kurz;
    }
}
