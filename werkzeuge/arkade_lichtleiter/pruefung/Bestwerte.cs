using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using Lernplattform.GodotSpiel.Arkade.SideScroller;
using Lichtleiter.Werkzeug;

namespace Lichtleiter.Pruefung;

/// <summary>
/// Weisung ARK-39 fuer „Lichtleiter“: die belegten Bestwerte B, aus denen das Spiel die zehn ausgedachten Plaetze jeder Bestenliste rechnet
/// (Datei <c>bestenliste_b.json</c> im Paket). Belegt mit dem automatischen Spieler der Regelpruefung im echten Regelwerk, ohne Ausbauteile:
/// je Abschnitt und Stufe seine Punkte und seine Zeit (er schafft jeden Abschnitt), die Reise je Stufe = Summe der Zeiten und Punkte der Abschnitte 1 bis 40
/// (so faehrt man sie), daneben wie vor der versunkenen Stadt 1 bis 30, die Endlosfahrt = sein bestes Ergebnis aus zehn Fahrten. So liegt Platz 1 (0,8 B bzw. 1,25 B) sicher unter dem, was im Spiel geht.
/// Die Pruefung vergleicht die Datei mit frisch gerechneten Werten: aendert sich ein Abschnitt, wird sie rot, bis die Datei neu geschrieben ist.
/// </summary>
public static class Bestwerte
{
    public const string Datei = "bestenliste_b.json";

    private static (Regeln R, bool Geschafft) Spiele(Abschnitt a, Werte w, bool ruhig, (int, int)? mit = null)
    {
        var r = new Regeln(a, w, ruhig, mit);
        var bot = new Automatik();
        while (r.Ausgang == Ausgang.Laeuft && r.Zeit < 1800)
        {
            r.Schritt(bot.Naechste(r));
        }
        return (r, r.Ausgang == Ausgang.Geschafft);
    }

    private static double Rund(double x) => Math.Round(x, 2);

    public static (JsonObject Werte, List<string> Fehler) Rechnen(IReadOnlyList<(string Name, Abschnitt Abschnitt)> missionen, Werte w)
    {
        var fehler = new List<string>();
        var abschnitte = new JsonObject();
        Dictionary<string, double> reise = new() { ["normal"] = 0, ["ruhig"] = 0 }, reise30 = new(reise);
        Dictionary<string, int> reisePunkte = new() { ["normal"] = 0, ["ruhig"] = 0 }, reise30Punkte = new(reisePunkte);
        foreach (var (name, a) in missionen)
        {
            foreach (var ruhig in new[] { false, true })
            {
                var stufe = ruhig ? "ruhig" : "normal";
                var (r, geschafft) = Spiele(a, w, ruhig);
                if (!geschafft || r.Punkte <= 0)
                {
                    fehler.Add($"{name} {stufe}: automatischer Spieler schafft es nicht ({r.Ausgang}, {r.Punkte} Punkte)");
                    continue;
                }
                abschnitte[$"{name}_{stufe}"] = new JsonObject { ["punkte"] = r.Punkte, ["zeit"] = Rund(r.Zeit) };
                // die Reise faehrt je Nummer den ersten Abschnitt des Pakets (Riff, nicht Riff bei Nacht)
                if (missionen.First(m => m.Abschnitt.Nummer == a.Nummer).Name == name)
                {
                    reise[stufe] += r.Zeit;
                    reisePunkte[stufe] += r.Punkte;
                    if (a.Nummer <= Reise.AlteReise)
                    {
                        reise30[stufe] += r.Zeit;
                        reise30Punkte[stufe] += r.Punkte;
                    }
                }
            }
        }
        // Endlosfahrt: immer Ruhig, alle Landschaften; je Fahrt so weit, wie der Spieler kommt (hoechstens 30 Etappen)
        var alle = missionen.Select(m => m.Abschnitt).ToList();
        var endlos = 0;
        for (var s = 1; s <= 10; s++)
        {
            (int Balken, int Punkte)? mit = null;
            for (var n = 1; n <= 30; n++)
            {
                var (r, geschafft) = Spiele(Reise.Etappe(alle, n, s * 7717, Reise.Stationen), w, true, mit);
                endlos = Math.Max(endlos, r.Punkte);
                if (!geschafft)
                {
                    break;
                }
                mit = (r.Balken, r.Punkte);
            }
        }
        return (new JsonObject
        {
            ["hinweis"] = "Bestwerte B der Bestenlisten (Weisung ARK-39), gerechnet von werkzeuge/arkade_lichtleiter/pruefung (Teil besten); nie von Hand aendern",
            ["abschnitte"] = abschnitte,
            ["reise_normal"] = Rund(reise30["normal"]),
            ["reise_ruhig"] = Rund(reise30["ruhig"]),
            ["reise_punkte_normal"] = reise30Punkte["normal"],
            ["reise_punkte_ruhig"] = reise30Punkte["ruhig"],
            ["reise40_normal"] = Rund(reise["normal"]),
            ["reise40_ruhig"] = Rund(reise["ruhig"]),
            ["reise40_punkte_normal"] = reisePunkte["normal"],
            ["reise40_punkte_ruhig"] = reisePunkte["ruhig"],
            ["endlos"] = endlos,
        }, fehler);
    }

    public static string Text(JsonObject o) => o.ToJsonString(new JsonSerializerOptions { WriteIndented = true }) + "\n";

    /// <summary>Teil „besten“: Datei pruefen; mit „schreiben“ neu schreiben.</summary>
    public static void Pruefen(string ordner, IReadOnlyList<(string Name, Abschnitt Abschnitt)> missionen, Werte w, bool schreiben, Action<string, bool, string> pruefe)
    {
        var (werte, fehler) = Rechnen(missionen, w);
        pruefe("Bestenliste: automatischer Spieler schafft jeden Abschnitt auf beiden Stufen (belegt B)", fehler.Count == 0, fehler.Count == 0 ? $"{missionen.Count * 2} Laeufe" : string.Join("; ", fehler));
        var pfad = Path.Combine(ordner, Datei);
        var neu = Text(werte);
        if (schreiben)
        {
            File.WriteAllText(pfad, neu);
        }
        var alt = File.Exists(pfad) ? File.ReadAllText(pfad) : "";
        pruefe($"Bestenliste: {Datei} passt zu den heutigen Abschnitten", alt == neu, alt.Length == 0 ? "Datei fehlt" : alt == neu ? string.Create(CultureInfo.InvariantCulture, $"Reise Normal {werte["reise40_normal"]} s und {werte["reise40_punkte_normal"]} Punkte, Endlos {werte["endlos"]} Punkte") : "veraltet: neu schreiben mit Teil „besten schreiben“");
    }
}
