using System.Globalization;
using System.Text;
using Lernplattform.Core.Daten;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Welle A 1.62.0 (Weisungen P12-883/884, Nico 12.12.2026: „Normales Mass ist 2 m Laenge bei einem Bett und Breite von kleinem
/// Bett 0,90 m und grossem Bett 1,40 m“): jede Liegeflaeche der Stadt hat eine Matratze von 2,00 m Laenge; das Einzelbett (und
/// die Matratze auf dem Boden) ist 0,90 m breit, das Doppelbett 1,40 m. Die Masse stehen als Ersatzstuecke wie die breiten
/// Grundrisse (<see cref="GrundrisseBreit"/>) in <see cref="Datei"/>, nur angehaengt in <c>inhalte_csharp/</c>; <c>inhalte/</c>
/// bleibt byte-gleich mit Python v0.63.2 und Nicos Stadt-Dateien bleiben byte-gleich (das Moebelhaus der Fassung bekommt die Masse
/// beim Laden wie die breiten Grundrisse). Ein Stueck gilt nur, wenn der alte Wert genau passt: ein von Nico im Werkzeug neu
/// gebautes Bett bleibt, wie er es gebaut hat. Spiel (Avalonia und Godot) und Werkzeug lesen denselben eingesetzten Inhalt.
/// Erzeugt wird die Datei einmal aus den alten Massen (<see cref="Erzeugen"/>); ein Test prueft, dass sie genau diesem Ergebnis
/// entspricht.
/// </summary>
/// <remarks>
/// Rechnung: die Bettmodelle (bedSingle, bedDouble) haben die Matratze auf <see cref="MatratzeAnteil"/> der Laenge (gemessen im
/// Modell: Matratze 10,0 von 11,25, Kopfteil 1,0, Fussende 0,25) und auf der ganzen Breite. Das Bett ist darum
/// 2,00 / (10 / 11,25) = 2,25 m lang (3,75 Einheiten zu 0,6 m, <see cref="Innenraum.Meter"/>), 0,90 m bzw. 1,40 m breit. Das
/// Kopfende bleibt an seiner Stelle (an der Wand), das Bett waechst zum Fussende; Rahmen und Kissen wachsen mit dem Modell.
/// </remarks>
public static class BettMasse
{
    /// <summary>Pfad der Datei (relativ zum Repo bzw. Name der eingebetteten Datei).</summary>
    public const string Datei = "inhalte_csharp/spiel/betten.json";

    /// <summary>Formatnummer der Datei (gleicher Aufbau wie <see cref="GrundrisseBreit.Datei"/>).</summary>
    public const long Format = 1;

    /// <summary>Laenge der Matratze in Metern (Nico P12-883/884).</summary>
    public const double MatratzeMeter = 2.0;

    /// <summary>Breite des Einzelbetts (und der Matratze auf dem Boden) in Metern (Nico P12-884).</summary>
    public const double EinzelMeter = 0.9;

    /// <summary>Breite des Doppelbetts in Metern (Nico P12-884).</summary>
    public const double DoppelMeter = 1.4;

    /// <summary>Anteil der Matratze an der Laenge der Bettmodelle (gemessen: 10,0 von 11,25).</summary>
    public const double MatratzeAnteil = 10.0 / 11.25;

    /// <summary>Ab dieser Breite (Einheiten) zeigt die Einrichtung das Doppelbett-Modell (vorher 2,4: das neue Doppelbett ist 2,33 breit).</summary>
    public const float DoppelAb = 2.0f;

    /// <summary>Meter je Einheit der Grundrisse (1 / <see cref="Innenraum.Meter"/>).</summary>
    private const double MeterJeEinheit = 0.6;

    /// <summary>Laenge eines Betts (Einheiten): 2,25 m = 3,75.</summary>
    public static double Laenge => MatratzeMeter / MatratzeAnteil / MeterJeEinheit;

    /// <summary>Breite (Einheiten): Einzelbett 0,90 m = 1,5, Doppelbett 1,40 m = 2,33.</summary>
    public static double Breite(bool doppel) => (doppel ? DoppelMeter : EinzelMeter) / MeterJeEinheit;

    /// <summary>Ist dieses Bett ein Doppelbett? Ware bzw. id „bett_doppel“, sonst nach der alten Breite (ab 2,4 Einheiten).</summary>
    public static bool Doppel(PyObjekt bett) =>
        Py.Str(Get(bett, "ware") ?? Get(bett, "id") ?? "") == "bett_doppel"
        || (Py.Str(Get(bett, "ware") ?? Get(bett, "id") ?? "") != "bett_einzel" && Py.Str(bett["typ"]) == "bett" && Py.F(bett["w"]) >= 2.4);

    /// <summary>Ein Liegemoebel (Bett oder Matratze) mit den neuen Massen (Kopie). Ausrichtung wie bisher: die laengere Seite ist h.</summary>
    public static PyObjekt Neu(PyObjekt bett)
    {
        var neu = (PyObjekt)Py.Kopie(bett)!;
        Py.Setzen(neu, "w", Breite(Doppel(bett)));
        Py.Setzen(neu, "h", Laenge);
        return neu;
    }

    private static bool Liegemoebel(object? o) => o is PyObjekt m && Py.Hat(m, "typ") && Py.Str(m["typ"]) is "bett" or "matratze";

    /// <summary>
    /// Erzeugt die Ersatzstuecke aus dem alten Spielinhalt (wie Python v0.63.2) und den alten Innenraeumen: jedes Moebel der
    /// Wohnungen mit Typ bett/matratze und jedes Bett in der Einrichtung eines Innenraums (Moebelhaus).
    /// </summary>
    public static GrundrisseBreit.Daten Erzeugen(PyObjekt inhalt, PyObjekt innenraeume)
    {
        var ersatz = new List<GrundrisseBreit.Ersatz>();
        void Dazu(string bereich, object[] pfad, PyObjekt alt)
        {
            var neu = Neu(alt);
            if (GrundrisseBreit.Pruefsumme(alt) != GrundrisseBreit.Pruefsumme(neu))
            {
                ersatz.Add(new GrundrisseBreit.Ersatz(bereich, pfad, GrundrisseBreit.Pruefsumme(alt), neu));
            }
        }
        foreach (var m in Liste(Objekt(inhalt["wohnungen"])["moebel"]).Where(Liegemoebel).Select(Objekt))
        {
            Dazu(GrundrisseBreit.Inhalt, ["wohnungen", "moebel", "@id:" + Py.Str(m["id"])], m);
        }
        foreach (var (ort, wert) in innenraeume.OrderBy(p => p.Key, StringComparer.Ordinal))
        {
            if (wert is not PyObjekt o || Get(o, "gebaeude") is not PyObjekt g)
            {
                continue;
            }
            if (Get(g, "flur") is PyObjekt flur && Get(flur, "deko") is List<object?> fd)
            {
                for (var i = 0; i < fd.Count; i++)
                {
                    if (Liegemoebel(fd[i]))
                    {
                        Dazu(GrundrisseBreit.Innenraeume, [ort, "gebaeude", "flur", "deko", (long)i], Objekt(fd[i]));
                    }
                }
            }
            foreach (var r in (Get(g, "raeume") as List<object?> ?? []).Select(Objekt))
            {
                var deko = Get(r, "deko") as List<object?> ?? [];
                for (var i = 0; i < deko.Count; i++)
                {
                    if (Liegemoebel(deko[i]))
                    {
                        Dazu(GrundrisseBreit.Innenraeume, [ort, "gebaeude", "raeume", "@id:" + Py.Str(r["id"]), "deko", (long)i], Objekt(deko[i]));
                    }
                }
            }
        }
        return new GrundrisseBreit.Daten(ersatz, new Dictionary<string, Flurbreite.Umrechnung>());
    }

    /// <summary>Text der Datei (ein Ersatzstueck je Zeile, json wie Python mit ensure_ascii=False).</summary>
    public static string Schreiben(GrundrisseBreit.Daten daten)
    {
        var t = new StringBuilder();
        t.Append("{\"_hinweis\": [\"Welle A 1.62.0 (Weisungen P12-883/884, Nico: Matratze 2,00 m lang, Einzelbett 0,90 m, Doppelbett 1,40 m breit): Masse der Betten und Matratzen.\", ");
        t.Append("\"Jedes Ersatzstueck gilt nur, wenn der alte Wert die Pruefsumme alt hat; erzeugt von BettMasse.Erzeugen, nie von Hand aendern.\"],\n");
        t.Append(CultureInfo.InvariantCulture, $"\"format\": {Format},\n\"wohnungen\": {{}},\n\"ersatz\": [\n");
        t.Append(string.Join(",\n", daten.Ersatz.Select(e => PythonJson.Standard(new PyObjekt
        {
            { "bereich", e.Bereich }, { "pfad", e.Pfad.Select(p => (object?)p).ToList() }, { "alt", e.Alt }, { "neu", e.Neu },
        }))));
        t.Append("\n]}\n");
        return t.ToString();
    }
}
