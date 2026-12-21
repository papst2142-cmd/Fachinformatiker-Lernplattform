using System.Globalization;
using System.Text.Json.Nodes;
using Lernplattform.Core.Stadtbau;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>Welle Grafik G1 (Weisung P12-182, Nico 1a): die Stufen der Grafik-Einstellungen.</summary>
public enum Grafikstufe
{
    Niedrig,
    Mittel,
    Hoch,
    Eigene,
}

/// <summary>
/// Welle Grafik G1 (Weisung P12-182, Kurzplan Meldung P12-109 Tabelle 2): die Werte einer Stufe, nur Darstellung.
/// <paramref name="FernAb"/> = ab diesem Kameraabstand die einfachen Fernformen (Haeuser, Fest-Deko, Autos, Paket-Netz);
/// <paramref name="GruenBis"/> = Kleingruen bis zu diesem Abstand (0 = aus); <paramref name="AutosHalb"/> = nur jedes
/// zweite Auto bzw. jede zweite Festgestalt wird gezeichnet (der Verkehr rechnet gleich, Busse immer);
/// <paramref name="Aufloesung"/> = Bildaufloesung der Stadt in Prozent (75 oder 100); <paramref name="BilderHoechstens"/> =
/// Bilder je Sekunde hoechstens (0 = so viele wie der Bildschirm). Spielstand, Fingerabdruecke, Stadt-Datei, Tueren, Wege,
/// Figur und Zielmarke sind in jeder Stufe gleich.
/// </summary>
public sealed record Grafikwerte(float FernAb, float GruenBis, bool AutosHalb, int Aufloesung, int BilderHoechstens)
{
    /// <summary>Ab diesem Abstand die Fernformen (gleiche Regel wie seit D1: groesser als <see cref="FernAb"/>).</summary>
    public bool Fern(float abstand) => abstand > FernAb;

    /// <summary>Kleingruen bei diesem Abstand (gleiche Regel wie seit Phase 8: bis einschliesslich <see cref="GruenBis"/>).</summary>
    public bool Gruen(float abstand) => GruenBis > 0 && abstand <= GruenBis;
}

/// <summary>
/// Welle Grafik G1 (Weisung P12-182): Stufen, ihre Werte und Grenzen, Merker und die automatische Wahl beim ersten Start.
/// Die Werte von „Mittel“ sind die Konstanten der Engine (<see cref="StadtSzene.FernAb"/>, <see cref="StadtSzene.GruenBis"/>,
/// <see cref="StadtbauGrenzen.Dreiecke"/>), damit Mittel genau dem Stand vor G1 entspricht (Spiel-Fotos pixelgleich).
/// </summary>
public static class Grafikstufen
{
    /// <summary>Merker in einstellungen.json: "niedrig", "mittel", "hoch" oder "eigene" (fehlt = automatische Wahl).</summary>
    public const string Schluessel = "grafik_stufe";

    /// <summary>Merker in einstellungen.json: die Einzelwerte der Stufe „Eigene“.</summary>
    public const string SchluesselEigene = "grafik_eigene";

    /// <summary>Fernform schon ab Abstand 12 (Plan Tabelle 2).</summary>
    public const float FernAbNiedrig = 12f;

    /// <summary>Kleingruen bis Abstand 30 bei „Hoch“.</summary>
    public const float GruenBisHoch = 30f;

    /// <summary>Bildaufloesung der Stadt bei „Niedrig“ in Prozent.</summary>
    public const int AufloesungNiedrig = 75;

    /// <summary>Bilder je Sekunde hoechstens bei „Niedrig“.</summary>
    public const int BilderNiedrig = 30;

    public static readonly Grafikwerte Niedrig = new(FernAbNiedrig, 0f, true, AufloesungNiedrig, BilderNiedrig);

    /// <summary>
    /// = Stand vor G1 (A 0.63.0): Fernform ab 25, Kleingruen bis 18, alle Autos, volle Aufloesung, keine Bildbremse
    /// (E1: die Tabelle nannte 60; eine Bremse auf 60 wirkt unter Windows an 120/144-Hz-Bildschirmen ungleichmaessig,
    /// darum zeichnet Mittel wie heute so oft wie der Bildschirm; 60 ist unter „Eigene“ waehlbar).
    /// </summary>
    public static readonly Grafikwerte Mittel = new(StadtSzene.FernAb, StadtSzene.GruenBis, false, 100, 0);

    /// <summary>Fernform nie (der groesste Kameraabstand ist <see cref="Kamera.AbstandMax"/>), Kleingruen bis 30.</summary>
    public static readonly Grafikwerte Hoch = new(Kamera.AbstandMax, GruenBisHoch, false, 100, 0);

    /// <summary>
    /// A 1.52.0 GPU-Fix F2 (Weisung P12-660/684): Stufe der anisotropen Filterung der Texturen nach der Stufe (bis A 1.51.0
    /// immer 8). Hoch 8, Niedrig 1 (aus), sonst (Mittel, Eigene) 2. Gemessen unter llvmpipe kostete 8x allein rund 40 % der
    /// GPU-Zeit im Winter.
    /// </summary>
    public static int Anisotropie(Grafikwerte w) => w.FernAb >= Kamera.AbstandMax ? 8 : w.FernAb <= FernAbNiedrig ? 1 : 2;

    /// <summary>Waehlbare Werte der Stufe „Eigene“ (je Wert genau diese, sonst gilt der Wert von Mittel).</summary>
    public static readonly IReadOnlyList<float> FernAbWahl = [FernAbNiedrig, StadtSzene.FernAb, Kamera.AbstandMax];

    /// <inheritdoc cref="FernAbWahl"/>
    public static readonly IReadOnlyList<float> GruenBisWahl = [0f, StadtSzene.GruenBis, GruenBisHoch];

    /// <inheritdoc cref="FernAbWahl"/>
    public static readonly IReadOnlyList<int> AufloesungWahl = [AufloesungNiedrig, 100];

    /// <inheritdoc cref="FernAbWahl"/>
    public static readonly IReadOnlyList<int> BilderWahl = [BilderNiedrig, 60, 0];

    /// <summary>Werte einer festen Stufe; „Eigene“ nimmt <paramref name="eigene"/> (ohne: Mittel).</summary>
    public static Grafikwerte Werte(Grafikstufe stufe, Grafikwerte? eigene = null) => stufe switch
    {
        Grafikstufe.Niedrig => Niedrig,
        Grafikstufe.Hoch => Hoch,
        Grafikstufe.Eigene => eigene ?? Mittel,
        _ => Mittel,
    };

    /// <summary>
    /// Grenzen je Stufe (Nico 2 = c): Niedrig 125 000 / 32, Mittel 160 000 / 40 (wie bisher), Hoch 200 000 / 48 (fuer
    /// starke Geraete); gilt fuer Gesamt- und Nahansicht. „Eigene“ darf bis zur Grenze von Hoch (E1). Das Werkzeug prueft
    /// jede Stadt gegen Mittel.
    /// </summary>
    public static (long Dreiecke, int Aufrufe) Grenze(Grafikstufe stufe) => stufe switch
    {
        Grafikstufe.Niedrig => (125_000, 32),
        Grafikstufe.Mittel => (StadtbauGrenzen.Dreiecke, StadtbauGrenzen.Aufrufe),
        _ => (200_000, 48),
    };

    /// <summary>Name im Merker.</summary>
    public static string Name(Grafikstufe stufe) => stufe switch
    {
        Grafikstufe.Niedrig => "niedrig",
        Grafikstufe.Hoch => "hoch",
        Grafikstufe.Eigene => "eigene",
        _ => "mittel",
    };

    /// <summary>Gemerkte Stufe; null, wenn der Merker fehlt oder keinen bekannten Wert hat (dann waehlt der erste Start).</summary>
    public static Grafikstufe? Lesen(JsonObject werte) =>
        werte[Schluessel] is JsonValue v && v.TryGetValue<string>(out var s)
            ? s switch
            {
                "niedrig" => Grafikstufe.Niedrig,
                "mittel" => Grafikstufe.Mittel,
                "hoch" => Grafikstufe.Hoch,
                "eigene" => Grafikstufe.Eigene,
                _ => null,
            }
            : null;

    /// <summary>Einzelwerte der Stufe „Eigene“; jeder unbekannte oder fehlende Wert = der Wert von Mittel.</summary>
    public static Grafikwerte EigeneLesen(JsonObject werte)
    {
        var o = werte[SchluesselEigene] as JsonObject;
        // Zahl aus der Datei (JsonElement) oder frisch gesetzt (int/double im Speicher)
        static double? Wert(JsonNode? n) =>
            n is not JsonValue v ? null
            : v.TryGetValue<double>(out var d) ? d
            : v.TryGetValue<int>(out var i) ? i
            : v.TryGetValue<long>(out var l) ? l
            : v.TryGetValue<float>(out var f) ? f
            : null;
        float Zahl(string name, IReadOnlyList<float> wahl, float vorgabe) =>
            Wert(o?[name]) is { } d && wahl.Contains((float)d) ? (float)d : vorgabe;
        int Ganz(string name, IReadOnlyList<int> wahl, int vorgabe) =>
            Wert(o?[name]) is { } d && d == Math.Floor(d) && wahl.Contains((int)d) ? (int)d : vorgabe;
        var halb = o?["autos_halb"] is JsonValue h && h.TryGetValue<bool>(out var b) ? b : Mittel.AutosHalb;
        return new Grafikwerte(
            Zahl("fern_ab", FernAbWahl, Mittel.FernAb),
            Zahl("gruen_bis", GruenBisWahl, Mittel.GruenBis),
            halb,
            Ganz("aufloesung", AufloesungWahl, Mittel.Aufloesung),
            Ganz("bilder", BilderWahl, Mittel.BilderHoechstens));
    }

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 3 = a): Einzelwerte aus <see cref="WerteJson"/> lesen (gleiche Regel wie
    /// <see cref="EigeneLesen"/>: ein unbekannter oder fehlender Wert = der Wert von Mittel).
    /// </summary>
    public static Grafikwerte WerteLesen(JsonObject o) => EigeneLesen(new JsonObject { [SchluesselEigene] = o.DeepClone() });

    /// <summary>
    /// Welle Ruckeln 2 (A 1.48.0, Weisung P12-582 Punkt 6, Nico P12-585/P12-586 Antwort 1a): am Mac zeichnen Niedrig und Mittel
    /// die Stadt nur in logischen Bildpunkten (MacBook 2880x1800 bei Skalierung 2: 1440x900, gestreckt); Hoch und Eigene bleiben
    /// in voller Aufloesung. Gilt NUR fuer den Mac (Chat E2): andere Geraete mit Skalierung ueber 100 % (S24 262 %, A9+ 150 %)
    /// bleiben unveraendert. Rueckgabe: hoechste Aufloesung in Prozent (100 = keine Grenze). Wird nach G6 neu beurteilt.
    /// </summary>
    public static int MacHoechstens(Grafikstufe stufe, double skalierung, bool mac) =>
        mac && (stufe is Grafikstufe.Niedrig or Grafikstufe.Mittel) && skalierung > 1.001
            ? Math.Clamp((int)Math.Floor((100 / skalierung) + 1e-9), 1, 100)
            : 100;

    /// <summary>Werte der gemerkten Stufe (ohne Merker: Mittel; der erste Start setzt ihn vorher).</summary>
    public static Grafikwerte Aktuell(JsonObject werte) => Werte(Lesen(werte) ?? Grafikstufe.Mittel, EigeneLesen(werte));

    /// <summary>
    /// Merker setzen (nur ueber <c>Einstellungen.Aendern</c> aufrufen). Patch A 1.20.4: das ist eine eigene Wahl; der Merker
    /// „automatisch gewaehlt“ faellt weg (danach aendert keine Pruefung mehr etwas).
    /// </summary>
    public static void Wert(JsonObject werte, Grafikstufe stufe)
    {
        werte[Schluessel] = Name(stufe);
        werte.Remove(SchluesselAuto);
    }

    /// <summary>Einzelwerte von „Eigene“ setzen (nur ueber <c>Einstellungen.Aendern</c> aufrufen); wie <see cref="Wert"/> eine eigene Wahl.</summary>
    public static void EigeneWert(JsonObject werte, Grafikwerte w)
    {
        EigeneSetzen(werte, w);
        werte.Remove(SchluesselAuto);
    }

    /// <summary>
    /// Patch A 1.20.4 (Weisung P12-457 Punkt 1): Merker in einstellungen.json: true = die Stufe waehlte das Programm (erster
    /// Start), der Nutzer hat sie nie selbst gewaehlt. Fehlt er (auch bei allen Spielstaenden vor A 1.20.4), gilt die Stufe als
    /// eigene Wahl und bleibt immer.
    /// </summary>
    public const string SchluesselAuto = "grafik_auto";

    /// <summary>Patch A 1.20.4: Merker in einstellungen.json: Ergebnis der Pruefung 60 FPS als Text (fehlt = noch nicht geprueft).</summary>
    public const string SchluesselPruefung = "grafik_pruefung";

    /// <summary>Patch A 1.20.4: automatische Wahl des ersten Starts merken (nur ueber <c>Einstellungen.Aendern</c>).</summary>
    public static void AutoWert(JsonObject werte, Grafikstufe stufe)
    {
        werte[Schluessel] = Name(stufe);
        werte[SchluesselAuto] = true;
    }

    /// <summary>Patch A 1.20.4: wurde die Stufe automatisch gewaehlt (nie selbst)?</summary>
    public static bool Automatisch(JsonObject werte) => werte[SchluesselAuto] is JsonValue v && v.TryGetValue<bool>(out var b) && b;

    /// <summary>
    /// Welle A 1.21.0 (Weisung P12-459, Nico 3a): Merker in einstellungen.json: Ergebnis der Pruefung 60 FPS mit dem 3D-Bild ohne
    /// Kopie (fehlt = seit A 1.21.0 noch nicht geprueft). Ein Geraet, das A 1.20.4 schon geprueft hat, prueft so genau einmal neu.
    /// </summary>
    public const string SchluesselPruefungRing = "grafik_pruefung_ring";

    /// <summary>
    /// Patch A 1.20.4: steht die Pruefung 60 FPS noch aus? (Nur bei automatisch gewaehlter Stufe.) Welle A 1.21.0 (Nico 3a): einmal
    /// je Fassung des 3D-Bilds, also nach dem Update auf A 1.21.0 genau einmal neu.
    /// </summary>
    public static bool PruefungOffen(JsonObject werte) => Automatisch(werte) && werte[SchluesselPruefungRing] is null;

    /// <summary>
    /// Patch A 1.20.4 (Weisung P12-457 Punkt 1): Ergebnis der Pruefung eintragen (nur ueber <c>Einstellungen.Aendern</c>). Ist
    /// die Stufe eine eigene Wahl, bleibt alles (Rueckgabe false). Sonst wird das Ergebnis gemerkt, und ein schwaches Geraet bekommt
    /// die Werte seiner Stufe mit hoechstens 30 Bildern je Sekunde (in den Optionen als „Eigene“ zu sehen und jederzeit zu aendern);
    /// der Merker „automatisch“ bleibt. Rueckgabe: true, wenn sich die Bilder je Sekunde aenderten.
    /// </summary>
    /// <remarks>
    /// Welle A 1.21.0 (Weisung P12-459, Nico 3a): die Pruefung laeuft nach dem Update einmal neu (<see cref="SchluesselPruefungRing"/>).
    /// Haelt das Geraet jetzt den Takt und hatte die erste Pruefung es auf 30 gesetzt, bekommt es wieder seine automatische Stufe
    /// (die Stufe, deren Werte mit 30 Bildern je Sekunde genau die heutigen sind). Rueckgabe true auch dann.
    /// </remarks>
    public static bool NachPruefung(JsonObject werte, Bildpruefung.Ergebnis ergebnis)
    {
        if (!Automatisch(werte) || werte[SchluesselPruefungRing] is not null)
        {
            return false;
        }
        var zweite = werte[SchluesselPruefung] is not null;
        werte[SchluesselPruefungRing] = ergebnis.Text;
        if (!zweite)
        {
            werte[SchluesselPruefung] = ergebnis.Text;
        }
        var aktuell = Aktuell(werte);
        if (!ergebnis.Schwach)
        {
            if (zweite && Lesen(werte) == Grafikstufe.Eigene
                && ((Grafikstufe[])[Grafikstufe.Mittel, Grafikstufe.Hoch]).FirstOrDefault(st => Werte(st) with { BilderHoechstens = BilderNiedrig } == aktuell) is var frueher
                && frueher != Grafikstufe.Niedrig)
            {
                werte[Schluessel] = Name(frueher);
                return true;
            }
            return false;
        }
        if (aktuell.BilderHoechstens == ergebnis.Bilder)
        {
            return false;
        }
        EigeneSetzen(werte, aktuell with { BilderHoechstens = ergebnis.Bilder });
        werte[Schluessel] = Name(Grafikstufe.Eigene);
        return true;
    }

    private static void EigeneSetzen(JsonObject werte, Grafikwerte w) => werte[SchluesselEigene] = WerteJson(w);

    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 3 = a): die Einzelwerte als JSON (gleiche Namen wie <see cref="SchluesselEigene"/>); so
    /// gibt die App sie auch dem Godot-Spiel mit (<c>Uebergabe.Werte</c>).
    /// </summary>
    public static JsonObject WerteJson(Grafikwerte w) => new()
    {
        ["fern_ab"] = (double)w.FernAb,
        ["gruen_bis"] = (double)w.GruenBis,
        ["autos_halb"] = w.AutosHalb,
        ["aufloesung"] = w.Aufloesung,
        ["bilder"] = w.BilderHoechstens,
    };

    /// <summary>
    /// Messbare Werte des Geraets fuer die automatische Wahl (null = das System liefert den Wert nicht). Welle G1 A 1.43.0:
    /// <paramref name="Modell"/> = Modellname des Geraets (Android <c>Build.MODEL</c>, PC null) fuer die <see cref="Geraeteliste"/>.
    /// </summary>
    public sealed record Geraet(bool Pc, long? RamBytes, int Kerne, string? Renderer, string? Modell = null);

    /// <summary>
    /// Welle Engine Grafik G1 (A 1.43.0, Weisung P12-561, Nico 2b): feste Vorgabe fuer Nicos Geraete, vor der Tabelle. Schluessel =
    /// Anfang des Modellnamens (Grossschrift), Wert = Stufe und Name fuer den Bericht. S24 Ultra = Hoch, Tab 12 Pro = Mittel
    /// (Bilder wie der Bildschirm, 60 Hz), Tab A8, Tab A9+ und Lenovo-Tab = Niedrig (30 Bilder). Gilt nur fuer die automatische
    /// Wahl; eine eigene Wahl bleibt immer.
    /// </summary>
    public static readonly IReadOnlyList<(string ModellAnfang, Grafikstufe Stufe, string Name)> Geraeteliste =
    [
        ("SM-S928", Grafikstufe.Hoch, "Galaxy S24 Ultra"),
        ("ATSPWI", Grafikstufe.Mittel, "Tab 12 Pro"),
        ("SM-X200", Grafikstufe.Niedrig, "Galaxy Tab A8"),
        ("SM-X205", Grafikstufe.Niedrig, "Galaxy Tab A8"),
        ("SM-X210", Grafikstufe.Niedrig, "Galaxy Tab A9+"),
        ("SM-X216", Grafikstufe.Niedrig, "Galaxy Tab A9+"),
        ("SM-X218", Grafikstufe.Niedrig, "Galaxy Tab A9+"),
        ("TB311", Grafikstufe.Niedrig, "Lenovo Tab"),
    ];

    /// <summary>Merker in einstellungen.json: die Geraeteliste wurde auf diesem Geraet angewandt (fehlt = noch nicht).</summary>
    public const string SchluesselListe = "grafik_liste";

    /// <summary>
    /// Welle G1 A 1.43.0 (Weisung P12-566, Nico 3a): einmal nach dem Update. Hat das Programm die Stufe selbst gewaehlt (Merker
    /// „automatisch“) und steht das Geraet in der <see cref="Geraeteliste"/>, bekommt es die Stufe der Liste (auch wenn die
    /// Pruefung 60 Bilder es auf „Eigene“ mit 30 gesetzt hatte); eine selbst gewaehlte Stufe bleibt immer. Danach nie wieder
    /// (Merker <see cref="SchluesselListe"/>). Nur ueber <c>Einstellungen.Aendern</c>. Rueckgabe: true, wenn sich die Stufe aenderte.
    /// </summary>
    public static bool NachListe(JsonObject werte, Geraet g)
    {
        if (werte[SchluesselListe] is not null)
        {
            return false;
        }
        werte[SchluesselListe] = 1;
        if (!Automatisch(werte) || AusListe(g) is not { } e || (Lesen(werte) == e.Stufe))
        {
            return false;
        }
        werte[Schluessel] = Name(e.Stufe);
        return true;
    }

    /// <summary>Eintrag der <see cref="Geraeteliste"/> fuer dieses Modell (nur Handy/Tablet), sonst null.</summary>
    public static (string ModellAnfang, Grafikstufe Stufe, string Name)? AusListe(Geraet g)
    {
        if (g.Pc || string.IsNullOrWhiteSpace(g.Modell))
        {
            return null;
        }
        var m = g.Modell.Trim().ToUpperInvariant();
        foreach (var e in Geraeteliste)
        {
            if (m.StartsWith(e.ModellAnfang, StringComparison.Ordinal))
            {
                return e;
            }
        }
        return null;
    }

    /// <summary>Ergebnis der automatischen Wahl mit der Zeile der festen Tabelle.</summary>
    public sealed record Wahl(Grafikstufe Stufe, string Regel);

    private const long Gb = 1024L * 1024 * 1024;

    /// <summary>
    /// A 1.50.0 (Nico, Option 0 zum langsamen Ubuntu-Bild): Texturen nur mit Grafikkarte. Zeichnet der Renderer nur mit dem
    /// Prozessor (<see cref="OhneGrafikkarte"/>), bleiben die Farben wie bis A 1.49.0; <paramref name="grund"/> ist dann die
    /// Zeile fuer den Problembericht, sonst leer.
    /// </summary>
    public static bool TexturenErlaubt(string? renderer, out string grund)
    {
        if (OhneGrafikkarte(renderer))
        {
            grund = "Texturen: aus: kein Grafikchip (" + renderer + "), Farben wie bisher";
            return false;
        }
        grund = "";
        return true;
    }

    /// <summary>
    /// Zeichnet der Renderer ohne Grafikkarte (nur mit dem Prozessor: llvmpipe, softpipe, SwiftShader, Microsoft Basic Render,
    /// „Software“)? Gilt fuer Zeile 1 der automatischen Wahl und seit A 1.50.0 fuer die Texturen (ohne Grafikkarte keine).
    /// </summary>
    public static bool OhneGrafikkarte(string? renderer)
    {
        var r = (renderer ?? "").ToUpperInvariant();
        return r.Contains("LLVMPIPE", StringComparison.Ordinal) || r.Contains("SOFTPIPE", StringComparison.Ordinal)
            || r.Contains("SWIFTSHADER", StringComparison.Ordinal) || r.Contains("BASIC RENDER", StringComparison.Ordinal)
            || r.Contains("SOFTWARE", StringComparison.Ordinal);
    }

    /// <summary>
    /// Nico 4 = b: automatische Wahl nach Geraet, nur einmal beim ersten Start (Merker fehlt), danach nie von allein.
    /// Feste Tabelle (erste passende Zeile gilt; seit A 1.43.0 davor Zeile 0 = <see cref="Geraeteliste"/>):
    /// <list type="number">
    /// <item>Zeichnung ohne Grafikkarte (llvmpipe, softpipe, SwiftShader, Microsoft Basic Render, „Software“) → Niedrig.</item>
    /// <item>Weniger als 6 GB Arbeitsspeicher oder weniger als 4 Kerne → Niedrig.</item>
    /// <item>Handy/Tablet: Adreno ab 700, Mali G7xx/G9xx, Immortalis oder Xclipse → Mittel; sonst Niedrig (Handys nie Hoch).</item>
    /// <item>PC mit eigener Grafikkarte (NVIDIA GeForce/RTX/Quadro, AMD Radeon RX/Pro, Intel Arc) und mindestens 16 GB → Hoch.</item>
    /// <item>Apple M Pro/Max/Ultra mit mindestens 16 GB → Hoch.</item>
    /// <item>Jeder andere PC (eingebaute Grafik, unbekannt) → Mittel.</item>
    /// </list>
    /// </summary>
    public static Wahl Automatisch(Geraet g)
    {
        // Welle G1 A 1.43.0 (Nico 2b): Zeile 0 = feste Geraeteliste vor der Tabelle
        if (AusListe(g) is { } liste)
        {
            return new(liste.Stufe, "0 Geraeteliste " + liste.Name);
        }
        var r = (g.Renderer ?? "").ToUpperInvariant();
        if (OhneGrafikkarte(g.Renderer))
        {
            return new(Grafikstufe.Niedrig, "1 Zeichnung ohne Grafikkarte");
        }
        if ((g.RamBytes is { } ram && ram < 6 * Gb) || g.Kerne < 4)
        {
            return new(Grafikstufe.Niedrig, "2 wenig Arbeitsspeicher oder Kerne");
        }
        if (!g.Pc)
        {
            return StarkesHandy(r)
                ? new(Grafikstufe.Mittel, "3 Handy/Tablet mit starker Grafik")
                : new(Grafikstufe.Niedrig, "3 Handy/Tablet ohne starke Grafik");
        }
        var genugRam = g.RamBytes is { } r16 && r16 >= 16 * Gb;
        if (genugRam && (r.Contains("GEFORCE", StringComparison.Ordinal) || r.Contains("RTX", StringComparison.Ordinal)
            || r.Contains("QUADRO", StringComparison.Ordinal) || r.Contains("RADEON RX", StringComparison.Ordinal)
            || r.Contains("RADEON PRO", StringComparison.Ordinal) || r.Contains("INTEL(R) ARC", StringComparison.Ordinal)
            || r.Contains("INTEL ARC", StringComparison.Ordinal)))
        {
            return new(Grafikstufe.Hoch, "4 PC mit eigener Grafikkarte");
        }
        if (genugRam && r.Contains("APPLE M", StringComparison.Ordinal)
            && (r.Contains(" PRO", StringComparison.Ordinal) || r.Contains(" MAX", StringComparison.Ordinal) || r.Contains(" ULTRA", StringComparison.Ordinal)))
        {
            return new(Grafikstufe.Hoch, "5 Apple M Pro/Max/Ultra");
        }
        return new(Grafikstufe.Mittel, "6 PC mit eingebauter oder unbekannter Grafik");
    }

    /// <summary>Starke Grafik am Handy: Adreno ab 700, Mali G7xx/G9xx, Immortalis, Xclipse.</summary>
    private static bool StarkesHandy(string r)
    {
        var a = r.IndexOf("ADRENO", StringComparison.Ordinal);
        if (a >= 0)
        {
            var ziffern = new string([.. r[a..].SkipWhile(c => !char.IsAsciiDigit(c)).TakeWhile(char.IsAsciiDigit)]);
            return int.TryParse(ziffern, NumberStyles.None, CultureInfo.InvariantCulture, out var nr) && nr >= 700;
        }
        var m = r.IndexOf("MALI-G", StringComparison.Ordinal);
        if (m >= 0)
        {
            var ziffern = new string([.. r[(m + 6)..].TakeWhile(char.IsAsciiDigit)]);
            return ziffern.Length >= 2 && (ziffern[0] == '7' || ziffern[0] == '9');
        }
        return r.Contains("IMMORTALIS", StringComparison.Ordinal) || r.Contains("XCLIPSE", StringComparison.Ordinal);
    }

    /// <summary>Geraetewerte dieses Geraets (PC = nicht Android); den Renderer kennt erst die Grafik.</summary>
    public static Geraet DiesesGeraet(string? renderer, string? modell = null) => DiesesGeraet(!OperatingSystem.IsAndroid(), renderer, modell);

    /// <summary>Geraetewerte dieses Rechners (Arbeitsspeicher laut .NET, Kerne); den Renderer kennt erst die Grafik.</summary>
    public static Geraet DiesesGeraet(bool pc, string? renderer, string? modell = null)
    {
        long? ram = null;
        try
        {
            var gesamt = GC.GetGCMemoryInfo().TotalAvailableMemoryBytes;
            ram = gesamt > 0 ? gesamt : null;
        }
        catch (Exception e) when (e is PlatformNotSupportedException or InvalidOperationException)
        {
            ram = null;
        }
        return new Geraet(pc, ram, Environment.ProcessorCount, renderer, pc ? null : modell);
    }
}
