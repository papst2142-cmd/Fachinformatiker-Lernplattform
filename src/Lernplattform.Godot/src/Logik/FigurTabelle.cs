using System.Globalization;
using System.Text;
using System.Text.Json;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.62.0 (Weisung P12-861, Schritt E1; Kurzplan B2P-30, Nicos Antworten F1/F3/F4/F5 = a): feste Tabelle der Figurteile im
/// Godot-Spiel (Quaternius UBC-Koerper, Fantasy-Outfits, eigene Alltagskleidung, UBC-Frisuren, UAL1-Bewegungen; alles CC0).
/// Die fertigen Dateien liegen unter <c>src/Lernplattform.Godot/figuren/</c> (Bau-Werkzeug <c>--figuren-bauen</c>).
/// Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class FigurTabelle
{
    /// <summary>Ordner der fertigen Figurteile im Godot-Projekt.</summary>
    public const string Ordner = "figuren";

    /// <summary>Koerper: Schluessel im Spiel -> Name in der UBC-Datei.</summary>
    public static readonly (string Schluessel, string Ubc)[] Koerper = [("mann", "Male"), ("frau", "Female")];

    /// <summary>Spielgroesse je Koerper in Metern (ganze Figur gleichmaessig skaliert, B2P-30 Abschnitt 1).</summary>
    public static float Groesse(string koerper) => koerper == "frau" ? 1.65f : 1.85f;

    /// <summary>Kleidung (Datei <c>kleidung_&lt;koerper&gt;_&lt;kleidung&gt;.glb</c>); Ranger hat eine Kapuze.</summary>
    public static readonly string[] Kleidungen = ["alltag", "peasant", "ranger"];

    /// <summary>
    /// A 1.63.0 (Kleidung ins Spiel, KW-Outfits der Kleidungswelle, eigene Arbeit, CC0): Kleidung je Koerper, Datei wie oben;
    /// Quelle beim Bau <c>kw/&lt;Male|Female&gt;_&lt;Name&gt;_Neutral.gltf</c> (farbneutral, Farbe je Teil im Spiel, KW-06).
    /// </summary>
    public static string[] KwKleidungen(string koerper) => koerper == "frau" ? ["bluse_rock", "hosenanzug", "jacke", "kleid"] : ["anzug", "hemd", "jacke"];

    /// <summary>Ist die Kleidung eine der Kleidungswelle (Haut-Regel FigurHautKw statt Haut-Schnitt)?</summary>
    public static bool IstKw(string kleidung) => FigurMischung.Teile(kleidung).Oberteil is "anzug" or "hemd" or "jacke" or "bluse_rock" or "hosenanzug" or "kleid";

    /// <summary>Name der KW-Quelle (<c>&lt;W&gt;_&lt;Name&gt;_Neutral.gltf</c>).</summary>
    public static string KwName(string kleidung) => kleidung switch
    {
        "anzug" => "Anzug", "hemd" => "Hemd", "jacke" => "Jacke", "bluse_rock" => "Bluse_Rock", "hosenanzug" => "Hosenanzug", "kleid" => "Kleid",
        _ => throw new ArgumentException(kleidung),
    };

    /// <summary>Alle Kleidung eines Koerpers: die drei ersten (A 1.62.0) und die der Kleidungswelle.</summary>
    public static string[] KleidungenVon(string koerper) => PruefListe?.Invoke(koerper)
        ?? (NurKleidungen.Value is { } nur ? Kleidungen.Concat(KwKleidungen(koerper)).Where(nur.Contains).ToArray() : [.. Kleidungen, .. KwKleidungen(koerper)]);

    /// <summary>
    /// A 1.65.0 (B2P-44 Baustein 3): Teilpruefung der Figurteile nur fuer diese Kleidungen (null = alle). Nur das Werkzeug
    /// (--figuren-pruefen --kleidung) setzt es; AsyncLocal wie jeder Schalter, der ein Ergebnis aendert (Sammelliste 307).
    /// </summary>
    public static readonly System.Threading.AsyncLocal<string[]?> NurKleidungen = new();

    /// <summary>
    /// A 1.65.0 (Weisung P12-958): nur fuer den Werkzeug-Lauf <c>--mischungen-pruefen</c> gesetzt: die Pruefungen je Kleidung laufen dann
    /// ueber diese Liste (gemischte Kombinationen) statt ueber die ganzen Outfits. Im Spiel immer null.
    /// </summary>
    public static Func<string, string[]>? PruefListe { get; set; }

    /// <summary>Kleidung mit Kopfbedeckung: die Frisur kommt in der Kapuzen-Fassung (P12-858).</summary>
    public static bool MitKapuze(string kleidung) => kleidung == "ranger";

    /// <summary>Frisuren je Koerper (Datei <c>frisur_&lt;koerper&gt;_&lt;frisur&gt;.glb</c>) -> UBC-Datei "Rigged to Head Bone".</summary>
    public static (string Frisur, string Datei)[] Frisuren(string koerper) =>
    [
        ("kurz", koerper == "frau" ? "Hair_BuzzedFemale" : "Hair_SimpleParted"),
        ("lang", "Hair_Long"),
        ("zopf", "Hair_Buns"),
        ("bart", "Hair_Beard"),
    ];

    /// <summary>
    /// Frisur-Datei zur Wahl im Aussehen (B2P-30 F4 = a: ohne freies Modell das naechste passende): Locken -> Lang, Glatze = keine.
    /// </summary>
    public static string? FrisurZu(string frisur) => frisur switch
    {
        "kurz" => "kurz",
        "lang" or "locken" => "lang",
        "zopf" => "zopf",
        _ => null,
    };

    /// <summary>Bart zur Wahl (Zusatzteil "bart"): Vollbart und Schnurrbart -> Vollbart (F4 = a), sonst keiner.</summary>
    public static bool MitBart(string bart) => bart is "vollbart" or "schnurrbart";

    /// <summary>Wurzelknochen der UAL1-Datei (Wurzelspur, im Spiel nicht auf die Figur angewandt).</summary>
    public const string Wurzel = "root";

    /// <summary>Die Bewegungen des Spiels aus UAL1 (unveraendert, Nicos Wahl B2P-30 Abschnitt 1; kein Winken P12-857).</summary>
    public static readonly string[] Bewegungen =
    [
        "Idle_Loop", "Idle_LookAround_Loop", "Idle_Talking_Loop",
        "Walk_Loop", "Jog_Fwd_Loop", "Sprint_Loop",
        "Crouch_Idle_Loop", "Crouch_Fwd_Loop",
        "Jump_Start", "Jump_Loop", "Jump_Land",
        "Sitting_Enter", "Sitting_Idle_Loop", "Sitting_Talking_Loop", "Sitting_Exit",
        "GroundSit_Enter", "GroundSit_Idle_Loop", "GroundSit_Exit",
        "Crawl_Enter", "Crawl_Idle_Loop", "Crawl_Fwd_Loop", "Crawl_Exit",
    ];

    /// <summary>Hoechste Kantenlaenge der Texturen in Bildpunkten (Originale bis 4 096; Frage 1 in B2P-32).</summary>
    public const int TexturGroesse = 1024;

    /// <summary>
    /// Bewegung davor fuer Bewegungen, in denen das Original nie mit dem Ballen am Boden steht (Robben, am Boden sitzen): sie halten
    /// die Hoehe vom Ende der Bewegung davor (Reihenfolge im Spiel: erst Enter, dann die Schleife).
    /// </summary>
    public static string? Vorgaenger(string bewegung) => bewegung switch
    {
        "Crawl_Idle_Loop" or "Crawl_Fwd_Loop" => "Crawl_Enter",
        "GroundSit_Idle_Loop" => "GroundSit_Enter",
        _ => null,
    };

    /// <summary>Bilder je Sekunde der Fusshoehen-Tabelle.</summary>
    public const int FussBilderJeS = 30;

    /// <summary>Alle Dateien der Figurteile (fuer Lizenz und Pruefung).</summary>
    public static IEnumerable<string> Dateien()
    {
        foreach (var (k, _) in Koerper)
        {
            yield return $"koerper_{k}.glb";
            foreach (var kl in KleidungenVon(k)) { yield return $"kleidung_{k}_{kl}.glb"; }
            foreach (var (f, _) in Frisuren(k)) { yield return $"frisur_{k}_{f}.glb"; }
        }
        yield return "bewegungen.glb";
        yield return "fusshoehe.json";
    }
}

/// <summary>
/// A 1.65.0 (Weisung P12-958, Plan B2P-51): gemischte Kleidung aus den vorhandenen Stuecken. Kennung "oberteil+unterteil+schuhe"
/// (Modelle; das Kleid deckt das Unterteil: "kleid+kleid+schuhe"), ein Modell allein heisst wie bisher. Die Figur nimmt je Stelle
/// die Netze dieses Modells und je Koerpergruppe die schon gebaute Haut des Stuecks, das die Gruppe bedeckt (<see cref="HautQuelle"/>).
/// </summary>
public static class FigurMischung
{
    /// <summary>Modelle mit mischbaren Stuecken je Koerper (wie Kleidungsteile.Mischbar).</summary>
    public static string[] Mischbar(string koerper) => koerper == "frau" ? ["alltag", "bluse_rock", "hosenanzug", "jacke", "kleid"] : ["alltag", "anzug", "hemd", "jacke"];

    public static bool IstMischung(string kleidung) => kleidung.Contains('+', StringComparison.Ordinal);

    /// <summary>Modelle je Stelle (kein Gemisch: dreimal dasselbe).</summary>
    public static (string Oberteil, string Unterteil, string Schuhe) Teile(string kleidung)
    {
        if (!IstMischung(kleidung)) { return (kleidung, kleidung, kleidung); }
        var t = kleidung.Split('+');
        if (t.Length != 3) { throw new ArgumentException("Mischung: " + kleidung); }
        return (t[0], t[1], t[2]);
    }

    /// <summary>Kennung einer Kombination (wie Kleidungsteile.Kennung).</summary>
    public static string Kennung(string oberteil, string unterteil, string schuhe) =>
        oberteil == unterteil && unterteil == schuhe ? oberteil : $"{oberteil}+{unterteil}+{schuhe}";

    /// <summary>
    /// A 1.65.0 (Weisung P12-961 Frage 3 = a): feste Stichprobe, die godot_spiel in jedem Lauf nachrechnet (je Koerper zwei gesperrte und
    /// zwei erlaubte Kombinationen, "koerper kennung").
    /// </summary>
    public static readonly string[] Stichprobe =
    [
        "mann hemd+alltag+alltag", "mann jacke+anzug+anzug", "mann alltag+anzug+alltag", "mann anzug+jacke+hemd",
        // frau bluse_rock+hosenanzug+alltag = Fund M3 (Weisung P12-965, Bund im Spiel stehend hinten), seit B2P-51b gesperrt
        "frau hosenanzug+bluse_rock+alltag", "frau bluse_rock+hosenanzug+alltag", "frau jacke+bluse_rock+alltag", "frau kleid+kleid+jacke",
    ];

    /// <summary>Hat das Unterteil einen Rock (Beine bleiben Haut)?</summary>
    public static bool MitRock(string unterteil) => unterteil is "bluse_rock" or "kleid";

    /// <summary>Alle gemischten Kombinationen eines Koerpers (ohne die neun ganzen Outfits), fuer die Mischungs-Pruefung.</summary>
    public static IEnumerable<string> Alle(string koerper)
    {
        var m = Mischbar(koerper);
        foreach (var o in m)
        {
            foreach (var u in o == "kleid" ? ["kleid"] : m.Where(x => x != "kleid"))
            {
                foreach (var s in m)
                {
                    var k = Kennung(o, u, s);
                    if (IstMischung(k)) { yield return k; }
                }
            }
        }
    }

    /// <summary>Stelle eines Kleidungsnetzes nach seinem Namen (<c>Male_Hemd_Hose</c>, <c>Female_Bluse_Rock_Rock</c>, auch <c>_fern</c>).</summary>
    public static string Stelle(string modell, string netz)
    {
        var n = netz.EndsWith("_fern", StringComparison.Ordinal) ? netz[..^5] : netz;
        if (n.EndsWith("_Schuhe", StringComparison.Ordinal)) { return "schuhe"; }
        if (modell == "kleid") { return "oberteil"; }
        return n.EndsWith("_Hose", StringComparison.Ordinal) || n.EndsWith("_Jeans", StringComparison.Ordinal) || n.EndsWith("_Rock", StringComparison.Ordinal)
            || n.EndsWith("_Radler", StringComparison.Ordinal) ? "unterteil" : "oberteil";
    }

    /// <summary>Stelle eines Netzes in der Kombination (welches Modell es liefert, steht in <paramref name="kleidung"/>).</summary>
    public static bool Nimmt(string kleidung, string modell, string netz)
    {
        var (o, u, s) = Teile(kleidung);
        return Stelle(modell, netz) switch
        {
            "schuhe" => s == modell,
            "unterteil" => u == modell,
            _ => o == modell,
        };
    }

    /// <summary>
    /// Haut je Koerpergruppe (FigurNetz.Gruppen, Kopf und Hals = ""): Arme, Rumpf, Kopf vom Oberteil, Beine vom Unterteil, Fuss vom
    /// Schuh; beim Rock der Fuss vom Rock-Modell (seine Haut laesst den Knoechel frei).
    /// </summary>
    public static string HautQuelle(string kleidung, string gruppe)
    {
        var (o, u, s) = Teile(kleidung);
        return gruppe switch
        {
            "oberschenkel" or "wade" => u,
            "fuss" => MitRock(u) ? u : s,
            _ => o,
        };
    }
}

/// <summary>Inhalt von <c>fusshoehe.json</c>: Dateihoehe je Koerper (m) und Fusshoehe je Koerper, Bewegung und Bild (m).</summary>
public sealed record FigurDaten(Dictionary<string, float> Hoehe, Dictionary<string, Dictionary<string, float[]>> Fuss);

/// <summary>Fusshoehe je Bewegung und Bild (P12-851 a), gespeichert in 1/10 mm (Meter der UBC-Datei vor der Spielgroesse).</summary>
public static class FigurFusshoehe
{
    /// <summary>
    /// Luecken (Bilder, in denen das Original nicht mit dem Ballen am Boden steht: Sprung, Robben) mit dem letzten Wert davor fuellen,
    /// am Anfang mit dem ersten gemessenen (bei einer Schleife dem letzten der Schleife); ohne jeden Messwert <paramref name="ersatz"/>
    /// (Endwert der Bewegung davor, <see cref="FigurTabelle.Vorgaenger"/>: wie die Probe, die den letzten Wert hielt).
    /// </summary>
    public static int[] Fuellen(float?[] roh, bool schleife, float ersatz = 0f)
    {
        var r = new int[roh.Length];
        var erste = Array.FindIndex(roh, x => x.HasValue);
        if (erste < 0)
        {
            Array.Fill(r, (int)Math.Round(ersatz * 10000f));
            return r;
        }
        var letzteGemessen = Array.FindLastIndex(roh, x => x.HasValue);
        float wert = schleife ? roh[letzteGemessen]!.Value : roh[erste]!.Value;
        for (var i = 0; i < roh.Length; i++)
        {
            if (roh[i] is { } w) { wert = w; }
            r[i] = (int)Math.Round(wert * 10000f);
        }
        return r;
    }

    public static string AlsJson(SortedDictionary<string, float> hoehe, SortedDictionary<string, SortedDictionary<string, int[]>> je)
    {
        var sb = new StringBuilder();
        sb.Append("{\"format\":1,\"bilder_je_s\":").Append(FigurTabelle.FussBilderJeS.ToString(CultureInfo.InvariantCulture)).Append(",\"einheit\":\"0.1 mm\",\"hoehe_m\":{");
        sb.Append(string.Join(",", hoehe.Select(x => $"\"{x.Key}\":{x.Value.ToString("0.000000", CultureInfo.InvariantCulture)}"))).Append('}');
        foreach (var (k, bew) in je)
        {
            sb.Append(",\n\"").Append(k).Append("\":{");
            var erst = true;
            foreach (var (n, w) in bew)
            {
                sb.Append(erst ? "\n" : ",\n").Append(" \"").Append(n).Append("\":[").Append(string.Join(",", w)).Append(']');
                erst = false;
            }
            sb.Append('}');
        }
        sb.Append("\n}\n");
        return sb.ToString();
    }

    /// <summary>Tabelle lesen: Dateihoehe je Koerper und Koerper -> Bewegung -> Hoehe je Bild in Metern (Datei-Massstab).</summary>
    public static FigurDaten Lesen(string json)
    {
        using var d = JsonDocument.Parse(json);
        var w = d.RootElement;
        if (w.GetProperty("format").GetInt32() != 1) { throw new InvalidDataException("fusshoehe.json: unbekanntes Format"); }
        var r = new Dictionary<string, Dictionary<string, float[]>>();
        var h = new Dictionary<string, float>();
        foreach (var (k, _) in FigurTabelle.Koerper)
        {
            var je = new Dictionary<string, float[]>();
            foreach (var p in w.GetProperty(k).EnumerateObject())
            {
                je[p.Name] = p.Value.EnumerateArray().Select(x => x.GetInt32() / 10000f).ToArray();
            }
            r[k] = je;
            h[k] = (float)w.GetProperty("hoehe_m").GetProperty(k).GetDouble();
        }
        return new FigurDaten(h, r);
    }

    /// <summary>Hoehe zur Zeit <paramref name="t"/> (s) einer Bewegung, linear zwischen zwei Bildern.</summary>
    public static float Bei(float[] werte, double t)
    {
        if (werte.Length == 0) { return 0f; }
        var x = Math.Clamp(t * FigurTabelle.FussBilderJeS, 0, werte.Length - 1);
        var i = (int)Math.Floor(x);
        var j = Math.Min(werte.Length - 1, i + 1);
        var f = (float)(x - i);
        return (werte[i] * (1f - f)) + (werte[j] * f);
    }
}

/// <summary>
/// Soll der Pruefung (pruef_sicht, P12-852/858): Koerpergruppen mit sichtbarer Haut ausser Kopf je Koerper und Kleidung
/// (Bezug B2P-19 Bild 03/05, Alltag B2P-26). Ranger und Bauer-Frau tragen Handschuhe: die Hand der Haut faellt dort ganz
/// weg (B2P-32 Fund: sonst stachen Fingerspitzen der Haut beim Faustschluss als Splitter aus dem Handschuh).
/// </summary>
public static class FigurSoll
{
    public static IReadOnlySet<string> Sichtbar(string koerper, string kleidung) => FigurMischung.IstMischung(kleidung)
        ? new HashSet<string>(new[] { "hand", "unterarm", "oberarm", "rumpf", "oberschenkel", "wade", "fuss" }
            .Where(g => Sichtbar(koerper, FigurMischung.HautQuelle(kleidung, g)).Contains(g)))
        : (koerper, kleidung) switch
    {
        // A 1.64.0 (P12-918 Punkt 8): Frau Alltag mit Unterarm bis 6 cm in den Aermel (vorher nur die Hand: Luecke am Handgelenk)
        // A 1.66.0 Teil 13 (Uebergabe Haupt 13 F3, E1): Rumpf-Haut bleibt unter weitem Stoff, wo mindestens 15 mm Luft bis zum Stoff
        // ist (FigurBau HautLuft, Teil 12; sonst Durchblick in den Pullover von unten, P12-974); darum "rumpf" bei Alltag, Bauer, Ranger
        ("mann", "peasant") or (_, "alltag") => new HashSet<string> { "hand", "rumpf", "unterarm" },
        (_, "ranger") or ("frau", "peasant") => new HashSet<string> { "rumpf" },
        // A 1.63.0 Kleidungswelle (KW, Haut-Regel FigurHautKw): bedeckte Haut bis 6 cm an freier Haut bleibt (HAUTRAND, eingezogen),
        // darum behalten Fuss (Hosensaum), Rumpf (Kragen), Unterarm (Manschette) und unter Rock/Kleid die Beine Haut-Ecken
        ("mann", "anzug" or "hemd" or "jacke") => new HashSet<string> { "fuss", "hand", "rumpf", "unterarm" },
        ("frau", "bluse_rock") => new HashSet<string> { "fuss", "hand", "oberschenkel", "rumpf", "unterarm", "wade" },
        // A 1.66.0 Teil 11: Frau Hosenanzug ohne Oberschenkel (unter der langen Hose bleibt seit Teil 10 keine Haut, Fund P12-957 N2)
        ("frau", "hosenanzug") => new HashSet<string> { "fuss", "hand", "rumpf", "unterarm", "wade" },
        // A 1.66.0 Teil 11: Frau Jacke wie die Hosen-Outfits des Mannes mit Fuss (Strumpf-Ring am Knoechel unter dem Hosensaum, Teil 10),
        // ohne Oberschenkel (unter der langen Hose bleibt dort seit Teil 10 keine Haut, Fund P12-957 N2/N3)
        ("frau", "jacke") => new HashSet<string> { "fuss", "hand", "rumpf", "unterarm", "wade" },
        ("frau", "kleid") => new HashSet<string> { "fuss", "hand", "oberarm", "oberschenkel", "rumpf", "unterarm", "wade" },
        _ => throw new ArgumentException($"{koerper} {kleidung}"),
    };
}
