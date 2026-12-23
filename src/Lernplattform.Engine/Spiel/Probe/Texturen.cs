using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle G5a (A 1.50.0, Weisungen P12-590/P12-591, Nico 1c): Texturen fuer Waende, Flachdaecher, Gehweg, Strasse, Gras und
/// Boeden innen. Die Textur wird nach der Lage der Flaeche in der Welt gelegt (Wand: waagrecht laengs der Wand, senkrecht nach
/// oben; Boden und Dach: von oben), darum braucht das Modell-Format keine Texturkoordinaten (<c>modelle.bin</c> bleibt FLGM 2).
/// <para>
/// Das Material einer Ecke steht als Marke auf dem Gruenanteil der Eckfarbe: <c>+16 * (Schicht + 1)</c> (wie Schnee +2 und
/// Leuchten +4 auf dem Rotanteil). Der Shader zieht die Marke vor allem anderen ab; ohne geladene Texturen zeichnet er die
/// Farbe wie bisher. Kein Byte mehr je Ecke, kein neuer Zeichenaufruf, Dreiecke gleich.
/// </para>
/// </summary>
public static partial class Texturen
{
    /// <summary>Eine Textur: Kennung (Dateiname ohne Endung), Art, Kantenlaenge einer Kachel in Metern, Quelle.</summary>
    public sealed record Eintrag(string Kennung, string Art, float KachelMeter, string Quelle);

    /// <summary>
    /// Alle Texturen in fester Reihenfolge; der Platz in der Liste ist die Schicht im Textur-Feld und die Marke. Nur
    /// anhaengen, nie umsortieren (Marken in gespeicherten Daten zeigen auf den Platz).
    /// </summary>
    public static readonly IReadOnlyList<Eintrag> Alle =
    [
        new("ph_beige_wall_001", "wand", 3.0f, "Poly Haven"),
        new("ph_plastered_wall", "wand", 2.0f, "Poly Haven"),
        new("acg_Plaster001", "wand", 2.0f, "ambientCG"),
        new("ph_red_brick", "wand", 1.4f, "Poly Haven"),
        new("ph_red_brick_03", "wand", 1.0f, "Poly Haven"),
        new("acg_Bricks060", "wand", 1.05f, "ambientCG"),
        new("ph_concrete_wall_008", "wand", 2.71f, "Poly Haven"),
        new("acg_Concrete034", "wand", 1.1f, "ambientCG"),
        new("acg_Concrete031", "wand", 2.0f, "ambientCG"),
        new("ph_bitumen", "dach", 20.0f, "Poly Haven"),
        new("acg_PavingStones081", "gehweg", 1.5f, "ambientCG"),
        new("ph_clean_asphalt", "strasse", 2.1f, "Poly Haven"),
        new("acg_Grass004", "gras", 1.4f, "ambientCG"),
        new("ph_laminate_floor_02", "holz", 1.7f, "Poly Haven"),
        new("acg_WoodFloor051", "holz", 1.8f, "ambientCG"),
        new("ph_floor_tiles_04", "fliesen", 4.0f, "Poly Haven"),
        new("ph_tiled_floor_001", "fliesen", 1.5f, "Poly Haven"),
        new("acg_Tiles107", "fliesen", 1.0f, "ambientCG"),
        new("acg_RoofingTiles006", "ziegel", 2.0f, "ambientCG"),
        new("acg_RoofingTiles008", "ziegel", 2.0f, "ambientCG"),
        new("ph_clay_roof_tiles_02", "ziegel", 2.0f, "Poly Haven"),
        new("ph_clay_roof_tiles_03", "ziegel", 2.0f, "Poly Haven"),
        new("ph_grey_roof_tiles_02", "ziegel", 2.0f, "Poly Haven"),
        new("ph_roof_09", "ziegel", 2.0f, "Poly Haven"),
        // Weisung P12-594 (Nico 2 und 3): Teppich je Gebaeude, Beton Muster 1
        new("acg_Carpet012", "teppich", 1.0f, "ambientCG"),
        new("acg_Carpet006", "teppich", 1.0f, "ambientCG"),
        new("acg_Carpet014", "teppich", 0.5f, "ambientCG"),
        new("ph_concrete_floor_worn_001", "beton", 3.0f, "Poly Haven"),
        // Weisung P12-597 (Nico 2b): heller Kies als Uferrand an Teichen und Fluss
        new("acg_Gravel022", "ufer", 1.0f, "ambientCG"),
        // A 1.51.0 Jahreszeiten (Nico 03.12.2026, Weisungen P12-609/P12-610, Entwurf P12-367/P12-368): Wiese im Fruehling,
        // Blumen (eigenes Bild mit Maske), Laub im Herbst (eigene Kachel aus Blaettern von ambientCG mit Maske), Schnee auf
        // Boden und Weg, Schnee auf Daechern, Eis; dazu die Wellen des Wassers (eigene Normal-Map, werkzeuge/texturen/wellen.py)
        new("acg_Grass008", "gras", 1.4f, "ambientCG"),
        new("eigen_Blumen", "blumen", 3.0f, "eigenes Werk"),
        new("eigen_Blumenm", "maske", 3.0f, "eigenes Werk"),
        new("eigen_LaubBunt", "laub", 2.4f, "eigenes Werk aus ambientCG"),
        new("eigen_LaubBuntm", "maske", 2.4f, "eigenes Werk aus ambientCG"),
        new("acg_Snow001", "schnee", 2.0f, "ambientCG"),
        new("acg_Snow002", "schnee", 2.0f, "ambientCG"),
        new("acg_Ice002", "eis", 8.0f, "ambientCG"),
        new("eigen_Wellen", "wasser", 4.0f, "eigenes Werk"),
        // A 1.51.0 (Tannen nach Nicos Vorbild, P12-638 bis P12-644): Nadelkleid (eigenes Werk, werkzeuge/texturen/nadeln.py)
        new("eigen_Nadeln", "nadel", 1.2f, "eigenes Werk"),
    ];

    /// <summary>
    /// Farbfaktor beim Packen (Entwurf P12-363 und Nico 1c P12-591): Tiles107 dunkler (0,62); die Wiese Grass004 auf die
    /// Helligkeit von heute (Mittelwert des Bilds wie der Boden #9CC48A heute, Faktor 1,80, Struktur bleibt).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, Vector3> Faktoren = new Dictionary<string, Vector3>
    {
        ["acg_Tiles107"] = new(0.62f),
        ["acg_Grass004"] = new(1.8036f),
        // Uferrand b (P12-597): Kies heller (Mittelwert des Bilds rund 120 auf rund 160, wie das helle Ufer #B9A77A heute)
        ["acg_Gravel022"] = new(1.35f),
        // A 1.51.0: Fruehlingswiese auf die Helligkeit der Wiese (wie Grass004, Entwurf P12-367)
        ["acg_Grass008"] = new(1.546f),
    };

    /// <summary>Marke Glas (kein Bild, Spiegelung und Toenung im Shader).</summary>
    public const int Glas = 40;

    /// <summary>
    /// A 1.51.0 (Fenster b, Nico 03.12.2026 19:24 MEZ, Weisung P12-609 Punkt 2): Marke Fensterbild (kein Bild; Rahmen, Sprossen,
    /// Fensterbank und Glas zeichnet der Shader aus u im Rot und v im Blau der Ecke, <see cref="Netz.FensterBild"/>).
    /// </summary>
    public const int Fenster = 41;

    /// <summary>
    /// A 1.51.0 (Weisung P12-610: Schnee auf der ganzen Flaeche von Sattel- und Flachdaechern): Marke einer Dachflaeche ohne
    /// Textur (Satteldach, solange die Ziegel aus sind; verschneite Dachflaechen). Ausser im Winter zeichnet der Shader die
    /// Farbe wie bisher, im Winter Schnee (<see cref="Jahreszeitschichten.SchneeDach"/>).
    /// </summary>
    public const int Dach = 42;

    /// <summary>
    /// A 1.51.0 (Wasser A, Weisung P12-606 Punkt 2/3): Marke der Wasserflaeche (Teiche, Fluss). Der Shader zeichnet Wellen aus
    /// der Normal-Map <c>eigen_Wellen</c>, Spiegelung des Himmels und Tiefe; im Winter Eis (<see cref="Jahreszeitschichten.Eis"/>).
    /// </summary>
    public const int Wasser = 43;

    /// <summary>
    /// A 1.51.0 (Tannen nach Nicos Vorbild, Weisungen P12-638 bis P12-644): Marke der Nadeln einer Tanne (<see cref="Tannenersatz"/>),
    /// +2 = mehr Schnee (bis <see cref="Tanne"/> + 3 fuer den Shader reserviert). Kein Bild, der Shader legt das Nadelkleid
    /// <c>eigen_Nadeln</c> nach der Lage in der Welt auf und faerbt nach der Jahreszeit.
    /// </summary>
    public const int Tanne = 44;

    /// <summary>A 1.51.0: Schichten der Jahreszeiten fuer den Shader (Kennungen fest in <see cref="Alle"/>).</summary>
    public static class Jahreszeitschichten
    {
        public static int WieseFruehling => Schicht("acg_Grass008");
        public static int Blumen => Schicht("eigen_Blumen");
        public static int BlumenMaske => Schicht("eigen_Blumenm");
        public static int Laub => Schicht("eigen_LaubBunt");
        public static int LaubMaske => Schicht("eigen_LaubBuntm");
        public static int SchneeBoden => Schicht("acg_Snow001");
        public static int SchneeDach => Schicht("acg_Snow002");
        public static int Eis => Schicht("acg_Ice002");
        public static int Wellen => Schicht("eigen_Wellen");
    }

    /// <summary>Hoechste Schicht + 1, die der Shader als Textur nimmt (darueber Sondermarken wie Glas).</summary>
    public const int Grenze = 40;

    /// <summary>
    /// A 1.51.0 (Laubbaeume, Weisungen P12-643/P12-646): Schichten, die keine Marke einer Ecke treffen kann, sondern nur der Shader
    /// mit ihrem Namen liest. Sie liegen in der Datei nach <see cref="Alle"/> (Schicht <see cref="Alle"/>.Count + i), darum
    /// bleiben alle Marken einer Ecke unter <see cref="Grenze"/> (die Sondermarken Glas bis Tanne unveraendert).
    /// </summary>
    public static readonly IReadOnlyList<Eintrag> Zusatz =
    [
        // Blattwerk der Laubbaeume (Helligkeit und Normal-Map) und seine Maske (Rot Zweige, Gruen Deckung, Blau Wert je Blatt),
        // eigenes Werk mit festem Samen (werkzeuge/texturen/laubblaetter.py)
        new("eigen_Blattwerk", "blatt", 1.5f, "eigenes Werk"),
        new("eigen_Blattwerkm", "maske", 1.5f, "eigenes Werk"),
    ];

    /// <summary>Alle Schichten der Datei in ihrer Reihenfolge: <see cref="Alle"/>, dann <see cref="Zusatz"/>.</summary>
    public static IReadOnlyList<Eintrag> Gepackt { get; } = [.. Alle, .. Zusatz];

    /// <summary>Schicht einer Zusatz-Textur in der Datei (-1 = unbekannt).</summary>
    public static int ZusatzSchicht(string kennung)
    {
        for (var i = 0; i < Zusatz.Count; i++)
        {
            if (Zusatz[i].Kennung == kennung)
            {
                return Alle.Count + i;
            }
        }
        return -1;
    }

    /// <summary>
    /// Welle G5b (Weisung P12-597 Punkt 4): Modelle, die nie eine Textur bekommen, auch nicht am Haus: Baeume, Pflanzen,
    /// Steine, Fest-Deko (Halloween, Weihnachten, Ostern, Graveyard), Figuren und Fahrzeuge.
    /// </summary>
    public static bool OhneTextur(string modell) =>
        modell.Contains("tree", StringComparison.Ordinal) || modell.Contains("plant", StringComparison.OrdinalIgnoreCase)
        || modell.Contains("bush", StringComparison.Ordinal) || modell.Contains("flower", StringComparison.Ordinal)
        || modell.Contains("rock", StringComparison.Ordinal) || modell.Contains("car_kit", StringComparison.Ordinal)
        || modell.Contains("nature", StringComparison.Ordinal) || modell == "bus" || modell == "bench"
        || modell.StartsWith("wd-", StringComparison.Ordinal) || modell.StartsWith("xm-", StringComparison.Ordinal)
        || modell.StartsWith("hw-", StringComparison.Ordinal) || modell.StartsWith("gy-", StringComparison.Ordinal)
        || modell.StartsWith("nk-", StringComparison.Ordinal) || modell.StartsWith("fest-", StringComparison.Ordinal)
        || modell.StartsWith("figur", StringComparison.Ordinal) || modell.StartsWith("car-", StringComparison.Ordinal)
        || modell.StartsWith("train-", StringComparison.Ordinal);

    /// <summary>Schicht einer Textur nach Kennung (-1 = unbekannt).</summary>
    public static int Schicht(string kennung)
    {
        for (var i = 0; i < Alle.Count; i++)
        {
            if (Alle[i].Kennung == kennung)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>Wert, der auf den Gruenanteil der Eckfarbe kommt.</summary>
    public static float Marke(int schicht) => 16f * (schicht + 1);

    /// <summary>
    /// Zusatz auf den Gruenanteil neben der Marke einer Wand, deren Fassadenfarbe gewaehlt ist (Weisung GU-45q Punkt 1): der Shader
    /// faerbt die Wandtextur dann mit der Eckfarbe ein (Struktur der Textur, Farbe des Hauses). Gilt nur an Waenden
    /// (<see cref="IstWand"/>): Laub und Tannen tragen neben ihrer Marke 0,5 + 12 · Lage (Weisung GU-45v), andere Farben bis 3 (Schnee).
    /// </summary>
    public const float FassadeGewaehlt = 8f;

    /// <summary>Ist die Schicht eine Wandtextur? Nur dort gibt es <see cref="FassadeGewaehlt"/>.</summary>
    public static bool IstWand(int schicht) => schicht >= 0 && schicht < Alle.Count && Alle[schicht].Art == "wand";

    /// <summary>Material einer Eckfarbe (-1 = keins) und die Farbe ohne Marke.</summary>
    public static (int Schicht, Vector3 Farbe) Lesen(Vector3 farbe)
    {
        if (farbe.Y < 15.5f)
        {
            return (-1, farbe);
        }
        var m = MathF.Floor(farbe.Y / 16f);
        var gruen = farbe.Y - (16f * m);
        return ((int)m - 1, farbe with { Y = IstWand((int)m - 1) && gruen > FassadeGewaehlt - 0.5f ? gruen - FassadeGewaehlt : gruen });
    }

    /// <summary>
    /// Vorgabe fuer den Bestand von Stadt 1 (Kurzplan P12-363 Abschnitt 4, Nico b: die Texturfarbe zaehlt): jede der 9
    /// Wandtexturen genau einmal. Haeuser ohne Eintrag bekommen eine Wandtextur nach ihrem Namen (fest, nicht zufaellig).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> WandVorgabe = new Dictionary<string, string>
    {
        ["kaufhaus"] = "ph_beige_wall_001",
        ["zuhause"] = "ph_plastered_wall",
        ["bahnsteig_bahnhof_2"] = "acg_Plaster001",
        ["elektromarkt"] = "ph_red_brick",
        ["talheim"] = "ph_red_brick_03",
        ["moebelhaus"] = "acg_Bricks060",
        ["bank"] = "ph_concrete_wall_008",
        ["bitweiche"] = "acg_Concrete034",
        ["amt"] = "acg_Concrete031",
    };

    /// <summary>Wandtextur eines Hauses (Kennung ohne „#Nummer“): Vorgabe, sonst fest nach dem Namen eine der 9 Wandtexturen.</summary>
    public static int WandSchicht(string kennung) =>
        WandVorgabe.TryGetValue(kennung, out var k) ? Schicht(k) : (int)(NamensZahl(kennung) % 9);

    /// <summary>Bitumen auf Flachdaechern.</summary>
    public static int Bitumen => Schicht("ph_bitumen");

    /// <summary>Boeden innen je Ort (Fliesen, Holz) laut Kurzplan P12-363; sonst Fliesen e und Holz a.</summary>
    public static readonly IReadOnlyDictionary<string, (string Fliesen, string Holz)> InnenVorgabe = new Dictionary<string, (string, string)>
    {
        ["bank"] = ("ph_floor_tiles_04", "acg_WoodFloor051"),
        ["kaufhaus"] = ("acg_Tiles107", "ph_laminate_floor_02"),
        ["moebelhaus"] = ("ph_tiled_floor_001", "acg_WoodFloor051"),
        ["elektromarkt"] = ("acg_Tiles107", "ph_laminate_floor_02"),
        ["amt"] = ("ph_tiled_floor_001", "ph_laminate_floor_02"),
    };

    /// <summary>
    /// Teppich je Gebaeude (Weisung P12-594, Nico 2a): Amt Carpet012 (dunkelgrau), Bitweiche Carpet006 (blau gemustert),
    /// Zuhause Carpet014 (hellgrau). Andere Gebaeude bekommen <see cref="TeppichSonst"/>, bis Nico entscheidet (Fertig-Meldung).
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> TeppichVorgabe = new Dictionary<string, string>
    {
        ["amt"] = "acg_Carpet012",
        ["bitweiche"] = "acg_Carpet006",
        ["zuhause"] = "acg_Carpet014",
    };

    /// <summary>Teppich in Gebaeuden ohne Eintrag in <see cref="TeppichVorgabe"/> (Weisung P12-594: bis zu Nicos Wahl Carpet012).</summary>
    public const string TeppichSonst = "acg_Carpet012";

    /// <summary>Beton in allen Gebaeuden (Weisung P12-594, Nico 3: Muster 1).</summary>
    public const string BetonAlle = "ph_concrete_floor_worn_001";

    /// <summary>
    /// Textur eines Innenbodens (-1 = keine, Boden wie bisher). <paramref name="wahl"/> = Textur aus dem Werkzeug (Feld
    /// <c>bodentextur</c> eines Raums, Kennung); sie gilt, wenn sie zur Bodenart passt (Teppich nur Teppich usw.).
    /// </summary>
    public static int InnenSchicht(string ort, string? boden, string? wahl = null)
    {
        var art = BodenArt(boden);
        if (art is null)
        {
            return -1;
        }
        if (wahl is not null && Schicht(wahl) is var w and >= 0 && Alle[w].Art == art)
        {
            return w;
        }
        var (fliesen, holz) = InnenVorgabe.TryGetValue(ort, out var v) ? v : ("ph_floor_tiles_04", "ph_laminate_floor_02");
        return art switch
        {
            "fliesen" => Schicht(fliesen),
            "holz" => Schicht(holz),
            "teppich" => Schicht(TeppichVorgabe.GetValueOrDefault(ort, TeppichSonst)),
            _ => Schicht(BetonAlle),
        };
    }

    /// <summary>SHA-256 der Kennungen (eine je Zeile); Packer und Programm vergleichen damit die Datei mit der Liste.</summary>
    public static byte[] ListenPruefsumme() => SHA256.HashData(Encoding.UTF8.GetBytes(string.Join("\n", Gepackt.Select(t => t.Kennung))));

    /// <summary>Feste Zahl aus einem Namen (FNV-1a), damit dasselbe Haus immer dieselbe Textur bekommt.</summary>
    public static uint NamensZahl(string s)
    {
        var h = 2166136261u;
        foreach (var c in s)
        {
            h = (h ^ c) * 16777619u;
        }
        return h;
    }
}
