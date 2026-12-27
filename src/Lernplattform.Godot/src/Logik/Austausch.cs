using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 1 (Weisung GP-31 B, Plan GP-14 Schritt 5): Austausch zwischen App und Godot-Teil nur ueber Dateien im Ordner
/// <c>&lt;Datenordner&gt;/godot/</c>, ein Schreiber je Datei: die App schreibt <see cref="UebergabeDatei"/> und
/// <see cref="WaechterDatei"/>, der Godot-Teil schreibt <see cref="RueckgabeDatei"/>,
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

    /// <summary>Zaehler des Godot-Teils waehrend einer Grafikweg-Messung (etwa 1 je Sekunde), fuer den <see cref="Waechter"/>.</summary>
    public const string LebtDatei = "lebt.txt";

    /// <summary>Grund, den der <see cref="Waechter"/> der App nach einem Haenger schreibt; der Godot-Teil liest ihn beim naechsten Start.</summary>
    public const string WaechterDatei = "waechter.txt";

    /// <summary>A 1.66.2 (GU-39 Frage 2a): erzwungener Startweg nach einem Absturz beim Start (<see cref="Startweg"/>); schreibt nur die App.</summary>
    public const string StartwegDatei = "startweg.txt";
    /// <summary>GP-50 Fund 2: Sperrdatei des laufenden Godot-Teils (nie zwei Godot-Teile mit demselben Austausch).</summary>
    public const string SperreDatei = "spiel.lock";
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

    /// <summary>GP-50 Fund 1 (Nico PC: Spiel kam im Fenster, die App im Vollbild dahinter): wie die App. true = Vollbild auf
    /// dem Bildschirm der App; false = Fenster an der Stelle und in der Groesse des App-Fensters.</summary>
    public bool Vollbild { get; init; }

    /// <summary>GP-50 Fund 1: Bildschirm der App (bei Vollbild) bzw. Fenster der App in Bildpunkten, links oben bezogen auf die
    /// linke obere Ecke aller Bildschirme zusammen (so zaehlt auch Godot); null = keine Angabe (Android, Tests).</summary>
    public FensterLage? Fenster { get; init; }

    /// <summary>
    /// Luecke L4 Teil 2 (Umstieg Godot): Optionen &gt; Steuerung &gt; „Knöpfe anordnen“. true = das Spiel oeffnet gleich den
    /// Bearbeiten-Modus (<see cref="AnordnenSitzung"/>); „Fertig“ und „Abbrechen“ beenden die Runde, die App zeigt wieder die Optionen.
    /// </summary>
    public bool Anordnen { get; init; }

    /// <summary>
    /// A 1.67.4 (Weisung EE-W7, Lenovo-Mess-Release): Optionen &gt; „Probe: Lernen in Godot (Messung)“. Nicht leer = der Godot-Teil
    /// oeffnet statt der Stadt den Probe-Startbildschirm „Lernen | Spielen“ mit dem Pruefungstrainer (nur lesen, Kopie des
    /// Lernstands). Inhalt: Farbwelt der App als "darstellung|grundfarbe|hintergrund" (wie <c>Einstellungen</c>), damit die Probe
    /// dieselben Farben zeigt. Leer = Spiel wie immer.
    /// </summary>
    public string LernProbe { get; init; } = "";

    /// <summary>
    /// Weisung EE-W14 (frueher Arkade-Zugang, Lenovo-Test): mit <see cref="LernProbe"/> zusammen oeffnet der Godot-Teil gleich die
    /// Arkade-Liste; "Zurueck" dort fuehrt in die App. Fehlt das Feld (aeltere App), bleibt alles wie bisher.
    /// </summary>
    public bool Arkade { get; init; }

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 3 = a, Nico: die Wahl wirkt): die Einzelwerte der Grafik aus den Optionen der App (auch bei
    /// „Eigene“; bei festen Stufen die Werte der Stufe): Einfache Formen ab Entfernung, Kleingruen, Autos, Aufloesung, Bilder je
    /// Sekunde hoechstens. Das Spiel nimmt sie statt der Werte der <see cref="Stufe"/>. null = keine Angabe (aeltere App, Proben):
    /// dann gelten die Werte der Stufe.
    /// </summary>
    public Grafikwerte? Werte { get; init; }

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 1 = a, Zugreise im Godot-Spiel): der Fahrplan am Bahnhof, wie die App ihn aus der Liste der
    /// Pakete bildet (<c>SpielZug.Fahrplan</c>: Stadt 1 zuerst, je Paket-Stadt fahrbar, Knopf „Paket fehlt (…) – Laden“ oder
    /// „Weitere Städte suchen“, Hinweis). Leer = kein Fahrplan (Proben, aeltere App).
    /// </summary>
    public IReadOnlyList<FahrplanStadt> Fahrplan
    {
        get => FahrplanAusText(_fahrplan);
        init => _fahrplan = FahrplanText(value);
    }

    private readonly string _fahrplan = "";

    /// <summary>A 1.67.0 (GU-45b Punkt 1): die geladenen Paket-Staedte (Kennung, Name, Stand, Pfad der Stadt-Datei im Datenordner).</summary>
    public IReadOnlyList<PaketStadtDatei> PaketStaedte
    {
        get => PaketStadtDatei.AusText(_paketStaedte);
        init => _paketStaedte = PaketStadtDatei.Text(value);
    }

    private readonly string _paketStaedte = "";

    /// <summary>A 1.67.0 (GU-45b Punkt 1): Zeile am Bahnhof nach einem Knopf des Fahrplans, den die App ausgefuehrt hat (z. B.
    /// „… ist geladen.“); leer = keine.</summary>
    public string FahrplanZeile { get; init; } = "";

    private static string FahrplanText(IReadOnlyList<FahrplanStadt> liste)
    {
        if (liste.Count == 0)
        {
            return "";
        }
        var a = new JsonArray();
        foreach (var f in liste)
        {
            var o = new JsonObject { ["name"] = f.Name, ["fahrbar"] = f.Fahrbar };
            if (f.Kennung is { } k)
            {
                o["kennung"] = k;
            }
            if (f.Knopf is { } kn)
            {
                o["knopf_aktion"] = kn.Aktion;
                o["knopf_name"] = kn.Name;
            }
            if (f.Hinweis is { } h)
            {
                o["hinweis"] = h;
            }
            a.Add(o);
        }
        return a.ToJsonString();
    }

    private static IReadOnlyList<FahrplanStadt> FahrplanAusText(string text) => text.Length == 0 ? [] : FahrplanLesen(JsonNode.Parse(text) as JsonArray);

    private static IReadOnlyList<FahrplanStadt> FahrplanLesen(JsonArray? a)
    {
        var liste = new List<FahrplanStadt>();
        foreach (var n in a ?? [])
        {
            if (n is not JsonObject o || Austausch.Txt(o, "name") is not { Length: > 0 } name)
            {
                continue;
            }
            var kennung = Austausch.Txt(o, "kennung") is { Length: > 0 } k ? k : null;
            var aktion = Austausch.Txt(o, "knopf_aktion");
            var knopfName = Austausch.Txt(o, "knopf_name");
            liste.Add(new FahrplanStadt(kennung, name, o["fahrbar"] is JsonValue v && v.TryGetValue<bool>(out var fb) && fb,
                aktion.Length > 0 && knopfName.Length > 0 ? (aktion, knopfName) : null, Austausch.Txt(o, "hinweis") is { Length: > 0 } h ? h : null));
        }
        return liste;
    }

    /// <summary>
    /// Phase 2 (Kurzplan GP-44 A4, Meldung GP-45 Teil P2-A): je Fachrichtung (ae, dpa, dv) der Stand des Fachrichtungs-Pakets,
    /// dessen Spielaufgaben (spiel.json) die App geprueft und angenommen hat, mit der Zahl dieser Aufgaben. Der Godot-Teil liest
    /// genau diese Datei aus der Paket-Ablage (gleicher Leser wie die App) und spielt nur, wenn die Zahl stimmt. Leer = keine.
    /// </summary>
    /// <para>Gespeichert als feste Zeile (sortiert), damit zwei Uebergaben mit gleichem Inhalt gleich sind (Vergleich des records).</para>
    public IReadOnlyDictionary<string, SpielPaket> SpielPakete
    {
        get => SpielPaket.AusZeile(_spielPakete);
        init => _spielPakete = SpielPaket.Zeile(value);
    }

    private readonly string _spielPakete = "";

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
        if (Vollbild)
        {
            o["vollbild"] = true;
        }
        if (Anordnen)
        {
            o["anordnen"] = true;
        }
        if (LernProbe.Length > 0)
        {
            o["lern_probe"] = LernProbe;
        }
        if (Arkade)
        {
            o["arkade"] = true;
        }
        if (Fenster is { } f)
        {
            o["fenster"] = f.Text();
        }
        if (Werte is { } w)
        {
            o["grafik_werte"] = Grafikstufen.WerteJson(w);
        }
        if (_fahrplan.Length > 0)
        {
            o["fahrplan"] = JsonNode.Parse(_fahrplan);
        }
        if (_paketStaedte.Length > 0)
        {
            o["paket_staedte"] = JsonNode.Parse(_paketStaedte);
        }
        if (FahrplanZeile.Length > 0)
        {
            o["fahrplan_zeile"] = FahrplanZeile;
        }
        if (RingA.Length > 0 || RingB.Length > 0 || RingGrund.Length > 0)
        {
            o["ring_a"] = RingA;
            o["ring_b"] = RingB;
            o["ring_grund"] = RingGrund;
        }
        if (SpielPakete.Count > 0)
        {
            var p = new JsonObject();
            foreach (var (fr, sp) in SpielPakete.OrderBy(e => e.Key, StringComparer.Ordinal))
            {
                p[fr] = new JsonObject { ["stand"] = sp.Stand, ["aufgaben"] = sp.Aufgaben };
            }
            o["spiel_pakete"] = p;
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
                Vollbild = o["vollbild"] is JsonValue v && v.TryGetValue<bool>(out var vb) && vb,
                Anordnen = o["anordnen"] is JsonValue an && an.TryGetValue<bool>(out var anb) && anb,
                LernProbe = Austausch.Txt(o, "lern_probe"),
                Arkade = o["arkade"] is JsonValue ark && ark.TryGetValue<bool>(out var arkb) && arkb,
                Fenster = FensterLage.Lesen(Austausch.Txt(o, "fenster")),
                SpielPakete = SpielPaket.Lesen(o["spiel_pakete"] as JsonObject),
                Werte = o["grafik_werte"] is JsonObject gw ? Grafikstufen.WerteLesen(gw) : null,
                Fahrplan = FahrplanLesen(o["fahrplan"] as JsonArray),
                PaketStaedte = PaketStadtDatei.Lesen(o["paket_staedte"] as JsonArray),
                FahrplanZeile = Austausch.Txt(o, "fahrplan_zeile"),
            };
    }
}

/// <summary>
/// A 1.67.0 (Weisung GU-45b Punkt 1 = a): eine geladene Paket-Stadt fuer die Zugreise im Godot-Spiel (wie
/// <c>PaketVerwaltung.Staedte</c> der App): Kennung, Name, Stand und Pfad der Stadt-Datei.
/// </summary>
public sealed record PaketStadtDatei(string Kennung, string Name, long Stand, string Datei)
{
    internal static string Text(IReadOnlyList<PaketStadtDatei> liste)
    {
        if (liste.Count == 0)
        {
            return "";
        }
        var a = new JsonArray();
        foreach (var p in liste)
        {
            a.Add(new JsonObject { ["kennung"] = p.Kennung, ["name"] = p.Name, ["stand"] = p.Stand, ["datei"] = p.Datei });
        }
        return a.ToJsonString();
    }

    internal static IReadOnlyList<PaketStadtDatei> AusText(string text) => text.Length == 0 ? [] : Lesen(JsonNode.Parse(text) as JsonArray);

    /// <summary>Nur vollstaendige Eintraege (Kennung, Name, Stand groesser 0, Datei); anderes faellt weg.</summary>
    public static IReadOnlyList<PaketStadtDatei> Lesen(JsonArray? a)
    {
        var liste = new List<PaketStadtDatei>();
        foreach (var n in a ?? [])
        {
            if (n is JsonObject o && Austausch.Txt(o, "kennung") is { Length: > 0 } k && Austausch.Txt(o, "name") is { Length: > 0 } name
                && o["stand"] is JsonValue sv && sv.TryGetValue<long>(out var stand) && stand > 0 && Austausch.Txt(o, "datei") is { Length: > 0 } datei)
            {
                liste.Add(new PaketStadtDatei(k, name, stand, datei));
            }
        }
        return liste;
    }
}

/// <summary>
/// Phase 2 (P2-A): Stand und Zahl der Spielaufgaben des angenommenen Fachrichtungs-Pakets einer Fachrichtung (siehe
/// <see cref="Uebergabe.SpielPakete"/>).
/// </summary>
public sealed record SpielPaket(long Stand, long Aufgaben)
{
    /// <summary>Die Fachrichtungen mit eigenem Paket (FISI spielt den Inhalt der App).</summary>
    public static readonly string[] Fachrichtungen = ["ae", "dpa", "dv"];

    /// <summary>Feste Zeile "ae=8/12;dv=3/5" (sortiert nach Fachrichtung).</summary>
    internal static string Zeile(IReadOnlyDictionary<string, SpielPaket> d) => string.Join(";",
        d.OrderBy(e => e.Key, StringComparer.Ordinal).Select(e => string.Create(CultureInfo.InvariantCulture, $"{e.Key}={e.Value.Stand}/{e.Value.Aufgaben}")));

    internal static IReadOnlyDictionary<string, SpielPaket> AusZeile(string zeile)
    {
        var d = new Dictionary<string, SpielPaket>(StringComparer.Ordinal);
        foreach (var teil in zeile.Split(';', StringSplitOptions.RemoveEmptyEntries))
        {
            var (fr, rest) = (teil[..teil.IndexOf('=')], teil[(teil.IndexOf('=') + 1)..]);
            var zahlen = rest.Split('/');
            d[fr] = new SpielPaket(long.Parse(zahlen[0], CultureInfo.InvariantCulture), long.Parse(zahlen[1], CultureInfo.InvariantCulture));
        }
        return d;
    }

    /// <summary>Nur gueltige Eintraege (bekannte Fachrichtung, Stand und Zahl groesser 0); alles andere faellt weg (nie still: dann
    /// spielt der Godot-Teil diese Fachrichtung nur zum Ansehen und sagt es im Protokoll).</summary>
    public static IReadOnlyDictionary<string, SpielPaket> Lesen(JsonObject? o)
    {
        var d = new Dictionary<string, SpielPaket>(StringComparer.Ordinal);
        foreach (var (fr, wert) in o?.ToList() ?? [])
        {
            if (Array.IndexOf(Fachrichtungen, fr) >= 0 && wert is JsonObject w && Austausch.Zahl(w, "stand") is > 0 and var stand
                && Austausch.Zahl(w, "aufgaben") is > 0 and var aufgaben)
            {
                d[fr] = new SpielPaket(stand, aufgaben);
            }
        }
        return d;
    }
}

/// <summary>
/// Rueckgabe des Godot-Teils an die App (am Ende jeder Runde): Grafikweg, Messwerte der Runde (Bilder/s Mitte und 95 %),
/// Ladezeit. Phase 1 schreibt keinen Spielstand zurueck.
/// </summary>
public sealed record Rueckgabe(string Weg, double LadenMs, double BilderJeS, double Mitte, double P95, string Hinweis)
{
    /// <summary>
    /// Phase 2 (Wunsch P2-C in Meldung GP-50): der Spieler hat in der Tafel einen Weg in den Lernteil gewaehlt (Knopf "Lernen"
    /// oder ein Suchtreffer, wie <c>SpielWege</c> der App). Die App oeffnet ihn nach der Runde. null = keiner.
    /// </summary>
    public LernWeg? LernWeg { get; init; }

    /// <summary>
    /// Umstieg Godot (GU-02, L9): Kennung des Wohnungsumbaus, dessen Hinweis das Spiel in dieser Runde gezeigt hat
    /// (<see cref="UmbauHinweis"/>); die App merkt ihn in einstellungen.json (<c>Wohnung.UmbauGesehen</c>). null = keiner.
    /// </summary>
    public string? UmbauGesehen { get; init; }

    /// <summary>
    /// Luecke L4 Teil 2: Ergebnis von „Knöpfe anordnen“ (<see cref="AnordnenSitzung.Ergebnis"/>); die App setzt es mit
    /// <see cref="AnordnenSitzung.Anwenden"/> in einstellungen.json. null = nichts zu speichern.
    /// </summary>
    public JsonObject? Knoepfe { get; init; }

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 4 = a): Belastung des Geraets beim letzten Aufenthalt in der Stadt dieser Runde (gemessen im
    /// Godot-Prozess mit derselben Engine-Klasse wie frueher die App, <see cref="Belastung"/>); null = nicht in der Stadt gewesen.
    /// Was das System nicht liefert, bleibt null (nie geschaetzt).
    /// </summary>
    public Belastung.Werte? Belastung { get; init; }

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 1 = a): der Spieler hat am Bahnhof „Paket fehlt (…) – Laden“ oder „Weitere Städte suchen“
    /// gewaehlt (Aktion wie <c>StadtSpiel.AktionPaketLaden</c>/<c>AktionPaketSuchen</c>). Die App fuehrt ihn aus und startet das
    /// Spiel gleich wieder (die Figur steht weiter am Bahnhof). null = keiner.
    /// </summary>
    public string? FahrplanKnopf { get; init; }

    public string Json()
    {
        var o = new JsonObject
        {
            ["format"] = Austausch.Format,
            ["weg"] = Weg,
            ["laden_ms"] = Math.Round(LadenMs, 1),
            ["bilder_je_s"] = Math.Round(BilderJeS, 1),
            ["bildabstand_mitte_ms"] = Math.Round(Mitte, 2),
            ["bildabstand_95_ms"] = Math.Round(P95, 2),
            ["hinweis"] = Hinweis,
        };
        if (LernWeg is { } w)
        {
            o["lernweg"] = w.Json();
        }
        if (UmbauGesehen is { Length: > 0 } u)
        {
            o["umbau_gesehen"] = u;
        }
        if (Knoepfe is { } k)
        {
            o["knoepfe"] = k.DeepClone();
        }
        if (FahrplanKnopf is { Length: > 0 } fk)
        {
            o["fahrplan_knopf"] = fk;
        }
        if (Belastung is { } b)
        {
            var bo = new JsonObject
            {
                ["bilder_je_s"] = Math.Round(b.BilderJeSekunde, 1),
                ["zeit_je_bild_ms"] = Math.Round(b.ZeitJeBildMs, 2),
                ["ram_bytes"] = b.RamBytes,
            };
            if (b.CpuProzent is { } c)
            {
                bo["cpu_prozent"] = Math.Round(c, 1);
            }
            if (b.GpuMs is { } g)
            {
                bo["gpu_ms"] = Math.Round(g, 2);
            }
            if (b.GpuProzent is { } gp)
            {
                bo["gpu_prozent"] = Math.Round(gp, 1);
            }
            o["belastung"] = bo;
        }
        return Austausch.Text(o);
    }

    public static Rueckgabe? Lesen(string? text)
    {
        var o = Austausch.Objekt(text);
        return o is null || Austausch.Zahl(o, "format") != Austausch.Format ? null
            : new Rueckgabe(Austausch.Txt(o, "weg"), Austausch.Kommazahl(o, "laden_ms"), Austausch.Kommazahl(o, "bilder_je_s"),
                Austausch.Kommazahl(o, "bildabstand_mitte_ms"), Austausch.Kommazahl(o, "bildabstand_95_ms"), Austausch.Txt(o, "hinweis"))
            {
                LernWeg = LernWeg.Lesen(o["lernweg"] as JsonObject),
                UmbauGesehen = Austausch.Txt(o, "umbau_gesehen") is { Length: > 0 } u ? u : null,
                Knoepfe = o["knoepfe"] is JsonObject k ? (JsonObject)k.DeepClone() : null,
                Belastung = BelastungLesen(o["belastung"] as JsonObject),
                FahrplanKnopf = Austausch.Txt(o, "fahrplan_knopf") is { Length: > 0 } fk ? fk : null,
            };
    }

    private static Belastung.Werte? BelastungLesen(JsonObject? b)
    {
        static double? Wahl(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<double>(out var d) ? d : null;
        return b is null || Wahl(b, "bilder_je_s") is not { } bilder || Wahl(b, "zeit_je_bild_ms") is not { } zeit
            || b["ram_bytes"] is not JsonValue rv || !rv.TryGetValue<long>(out var ram)
            ? null
            : new Belastung.Werte(bilder, zeit, ram, Wahl(b, "cpu_prozent"), Wahl(b, "gpu_ms"), Wahl(b, "gpu_prozent"));
    }

    public static string Zahl(double d) => d.ToString("0.0", CultureInfo.InvariantCulture);
}

/// <summary>
/// Phase 2 (Wunsch P2-C, Meldung GP-50): Weg aus der Tafel in den Lernteil, wie <c>SpielWege</c> der App: <see cref="Karten"/>
/// (Karteikarten zu Fachbereich und Thema, beide wahlweise) oder <see cref="Suchtreffer"/> (ein Treffer der Suche).
/// </summary>
public sealed record LernWeg(string Art, string? Fachbereich, string? Thema, Core.Suche.SuchTreffer? Treffer)
{
    public const string ArtKarten = "karten";
    public const string ArtTreffer = "treffer";

    public static LernWeg Karten(string? fachbereich, string? thema) => new(ArtKarten, fachbereich, thema, null);

    public static LernWeg Suchtreffer(Core.Suche.SuchTreffer t) => new(ArtTreffer, null, null, t);

    public JsonObject Json()
    {
        var o = new JsonObject { ["art"] = Art };
        if (Treffer is { } t)
        {
            o["treffer_art"] = t.Art;
            o["fachbereich"] = t.Fachbereich;
            o["titel"] = t.Titel;
            o["detail"] = t.Detail;
        }
        else
        {
            o["fachbereich"] = Fachbereich;
            o["thema"] = Thema;
        }
        return o;
    }

    private static string? Wahl(JsonObject o, string name) => o[name] is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// <summary>null bei fehlendem oder unbekanntem Weg (dann bleibt die App, wo sie ist).</summary>
    public static LernWeg? Lesen(JsonObject? o) => o is null ? null : Wahl(o, "art") switch
    {
        ArtKarten => Karten(Wahl(o, "fachbereich"), Wahl(o, "thema")),
        ArtTreffer when Wahl(o, "treffer_art") is { } art && Wahl(o, "titel") is { } titel =>
            Suchtreffer(new Core.Suche.SuchTreffer(art, Wahl(o, "fachbereich"), titel, Wahl(o, "detail") ?? "")),
        _ => null,
    };
}

/// <summary>GP-50 Fund 1: Rechteck in Bildpunkten ("x,y,breite,hoehe"), bezogen auf die linke obere Ecke aller Bildschirme.</summary>
public sealed record FensterLage(int X, int Y, int Breite, int Hoehe)
{
    public string Text() => string.Create(CultureInfo.InvariantCulture, $"{X},{Y},{Breite},{Hoehe}");

    public int MitteX => X + (Breite / 2);

    public int MitteY => Y + (Hoehe / 2);

    /// <summary>Liest "x,y,breite,hoehe"; null bei fehlender oder falscher Angabe (dann die Vorgabe des Godot-Teils).</summary>
    public static FensterLage? Lesen(string? text)
    {
        var t = (text ?? "").Split(',');
        if (t.Length != 4)
        {
            return null;
        }
        var z = new int[4];
        for (var i = 0; i < 4; i++)
        {
            if (!int.TryParse(t[i], NumberStyles.Integer, CultureInfo.InvariantCulture, out z[i]))
            {
                return null;
            }
        }
        return z[2] > 0 && z[3] > 0 ? new FensterLage(z[0], z[1], z[2], z[3]) : null;
    }

    /// <summary>Index des Bildschirms (aus <paramref name="bildschirme"/>), der die Mitte enthaelt; sonst der mit der groessten
    /// Ueberschneidung; -1 ohne Ueberschneidung.</summary>
    public int Bildschirm(IReadOnlyList<FensterLage> bildschirme)
    {
        var best = -1;
        long bestFlaeche = 0;
        for (var i = 0; i < bildschirme.Count; i++)
        {
            var b = bildschirme[i];
            if (MitteX >= b.X && MitteX < b.X + b.Breite && MitteY >= b.Y && MitteY < b.Y + b.Hoehe)
            {
                return i;
            }
            long w = Math.Min(X + Breite, b.X + b.Breite) - Math.Max(X, b.X), h = Math.Min(Y + Hoehe, b.Y + b.Hoehe) - Math.Max(Y, b.Y);
            if (w > 0 && h > 0 && w * h > bestFlaeche)
            {
                (best, bestFlaeche) = (i, w * h);
            }
        }
        return best;
    }

    /// <summary>Startargumente der Engine (vor "--") fuer Windows: Lage und Groesse gleich beim ersten Bild (kein Sprung).</summary>
    public static IReadOnlyList<string> Startargumente(Uebergabe? u)
    {
        if (u?.Fenster is not { } f)
        {
            return [];
        }
        var lage = string.Create(CultureInfo.InvariantCulture, $"{f.X},{f.Y}");
        return u.Vollbild
            ? ["--position", lage, "--fullscreen"]
            : ["--position", lage, "--resolution", string.Create(CultureInfo.InvariantCulture, $"{f.Breite}x{f.Hoehe}")];
    }
}
