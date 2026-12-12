using Lernplattform.Core.Inhalte;
using Lernplattform.Core.Pruefung;
using Lernplattform.Core.Pruefung.Echt;
using Lernplattform.Core.Texte;
using Lernplattform.Programm;

namespace Lernplattform.Views;

/// <summary>
/// Welle A 1.15.0 (Weisungen P12-406/P12-407): was die Seiten der Pruefungsteile zeigen, je Sicht (Fachrichtung) einmal im
/// Hintergrund gerechnet (<see cref="TeilUeben.Inhalte"/> fuer Teil 1 und die drei schriftlichen Bereiche, Saetze im echten
/// Format je Teil). Die Zahlen stehen dadurch beim ersten Oeffnen sofort; der Stand (Lernstand) kommt bei jedem Zeigen neu.
/// </summary>
public static class PruefungsteilDaten
{
    public sealed record Daten(Fachrichtung Fachrichtung, IReadOnlyDictionary<string, TeilInhalte> Teile,
        IReadOnlyDictionary<string, IReadOnlyList<EchtSatz>> Saetze, int Testprojekte)
    {
        /// <summary>U525 U0: Übungsaufgaben im Format 2026 je Teil (b1, b2; sonst leer).</summary>
        public IReadOnlyDictionary<string, IReadOnlyList<Uebungsaufgabe>> Uebungen { get; init; } =
            new Dictionary<string, IReadOnlyList<Uebungsaufgabe>>(StringComparer.Ordinal);

        /// <summary>Zahl der bisherigen AP2-Szenarien (Lernstand-Stelle einer alten Übungsaufgabe = diese Zahl + Stelle in der Datei).</summary>
        public int Ap2Bisher { get; init; }
    }

    private static readonly Dictionary<string, Task<Daten?>> Gemerkt = new(StringComparer.Ordinal);
    private static readonly Lock Sperre = new();

    /// <summary>Daten der aktuellen Sicht (gemerkt, bis sich die Inhalte aendern).</summary>
    public static Task<Daten?> Fuer(string sicht, Task<Lerninhalte?> inhalte)
    {
        lock (Sperre)
        {
            if (!Gemerkt.TryGetValue(sicht, out var aufgabe) || (aufgabe.IsCompleted && aufgabe.Result is null))
            {
                aufgabe = Task.Run(() => RechnenAsync(sicht, inhalte));
                Gemerkt[sicht] = aufgabe;
            }
            return aufgabe;
        }
    }

    /// <summary>Nach dem Laden oder Entfernen eines Pakets: neu rechnen.</summary>
    public static void Vergessen()
    {
        lock (Sperre)
        {
            Gemerkt.Clear();
        }
    }

    /// <summary>Im Hintergrund vorab rechnen (nach dem Start bzw. nach einem Wechsel der Fachrichtung).</summary>
    public static void Vorab() => _ = Fuer(Zustand.Sicht, Zustand.Inhalte);

    private static async Task<Daten?> RechnenAsync(string sicht, Task<Lerninhalte?> laden)
    {
        try
        {
            if (await laden is not { } inhalte)
            {
                return null;
            }
            var gewicht = await Zustand.Gewicht;
            var fachrichtung = Fachrichtung.Nach(sicht);
            var klausur = new KlausurInhalte(inhalte);
            var teile = new Dictionary<string, TeilInhalte>(StringComparer.Ordinal);
            var saetze = new Dictionary<string, IReadOnlyList<EchtSatz>>(StringComparer.Ordinal);
            var uebungen = new Dictionary<string, IReadOnlyList<Uebungsaufgabe>>(StringComparer.Ordinal);
            // U525 (Lauf 1578): nur die Teile dieser Fachrichtung und AP1 (gleich geprueft), nicht alle neun Dateien
            var uebungBestand = Zustand.UebungSicht(fachrichtung.Id);
            foreach (var seite in Pruefungsteile.ReiterSeiten)
            {
                var rolle = Pruefungsteile.Rolle(seite);
                teile[seite] = TeilUeben.Inhalte(inhalte, gewicht, klausur, fachrichtung, rolle);
                saetze[seite] = rolle == Pruefungsteile.Wiso ? [] : Zustand.EchtBestand.Fuer(rolle, fachrichtung.Id);
                // P12-764: FISI ueber die Fachrichtung "si"; AP1 auf der Seite AP1, die AP1-Aufgaben zur WiSo im Teil WiSo
                uebungen[seite] = rolle switch
                {
                    EchtSaetze.B1 or EchtSaetze.B2 => uebungBestand.Fuer(fachrichtung.Id, rolle),
                    EchtSaetze.Ap1 => uebungBestand.FuerAp1(wiso: false),
                    Pruefungsteile.Wiso => uebungBestand.FuerAp1(wiso: true),
                    _ => [],
                };
            }
            return new Daten(fachrichtung, teile, saetze, inhalte.Testprojekte.Count)
            {
                Uebungen = uebungen,
                Ap2Bisher = inhalte.Alle.Bisher.Ap2Szenarien.Count,
            };
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
            return null;
        }
    }

    /// <summary>Kennungen der Saetze eines Teils, die man schon einmal im echten Format bearbeitet hat.</summary>
    public static HashSet<string> Bearbeitet(Fachrichtung fachrichtung, string seite, IEnumerable<KlausurEintrag> verlauf)
    {
        var art = EchtArten.Art(fachrichtung, Pruefungsteile.Rolle(seite));
        return [.. EchtArten.Nur(verlauf).Where(e => e.Art == art && e.Daten is System.Text.Json.Nodes.JsonObject)
            .Select(e => Json.Text(((System.Text.Json.Nodes.JsonObject)e.Daten!)["satz"]) ?? "")];
    }
}
