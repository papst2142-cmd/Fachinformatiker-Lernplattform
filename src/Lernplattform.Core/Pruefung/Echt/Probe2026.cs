using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Lernplattform.Core.Texte;

namespace Lernplattform.Core.Pruefung.Echt;

/// <summary>Eine gezogene Probeklausur: Fachrichtung (Sicht beim Start), Bereich (ap1, b1, b2) und die Kennungen der Übungsaufgaben.</summary>
public sealed record ProbeLauf(string Fachrichtung, string Rolle, IReadOnlyList<string> Kennungen);

/// <summary>
/// U525 (Weisung P12-802, Nico 10.12.2026 19:05 MEZ „Ja, so bauen“, Entwurf U525-15): Probeklausur aus den Übungsaufgaben 2026.
/// Abnahmesaetze aus Meldung U525-15:
/// <list type="number">
/// <item>„Starten“ zieht per Zufall genau 4 Übungsaufgaben der Sicht (AP1 ohne WiSo) mit zusammen genau 100 Punkten (Strukturblatt
/// 2026, Weisung P12-812/813): ab 4 Themen 4 verschiedene, Themen und Aufgaben der zuletzt gezogenen Probeklausur desselben Bereichs
/// nachrangig (<see cref="Ziehen"/>).</item>
/// <item>Ablauf, Uhr (Minuten des Bereichs), Anlagen, Abgabe, Selbstbewertung und Ergebnisseite wie beim echten Format: die Aufgaben
/// werden zu einem Satz zusammengesetzt (<see cref="Bauen"/>, Anlagen fortlaufend nummeriert), der im Ablauf der Pruefung laeuft.</item>
/// <item>Eigene Art <see cref="Art"/> ohne Note, nicht im Gesamtergebnis; jede Aufgabe zaehlt als bearbeitete Übung ueber ihre
/// Kennung (<see cref="Aufgaben"/>, gelesen von <see cref="Uebung2026.Letzte"/>).</item>
/// <item>Ohne 100er-Kombination ist „Starten“ ausgegraut (<see cref="Startbar"/>), ohne Übungen ebenso.</item>
/// <item>Minuten = Pruefungszeit des Bereichs, Aufgaben = <see cref="AufgabenJeLauf"/>.</item>
/// </list>
/// </summary>
public static class Probe2026
{
    public const string Art = "probe_2026";

    /// <summary>Kennung des zusammengesetzten Satzes: „probe_2026:&lt;fr&gt;:&lt;rolle&gt;:&lt;k1&gt;+&lt;k2&gt;…“.</summary>
    public const string Vorsilbe = Art + ":";

    /// <summary>Schluessel im gespeicherten Ergebnis: Fachrichtung, Bereich und je Aufgabe Kennung, Punkte, Hoechstpunkte.</summary>
    public const string Schluessel = "probe";

    public static bool IstProbe(string? art) => art == Art;

    public static bool IstKennung(string? kennung) => kennung is not null && kennung.StartsWith(Vorsilbe, StringComparison.Ordinal);

    public static string Kennung(string fachrichtung, string rolle, IEnumerable<Uebungsaufgabe> aufgaben) =>
        Vorsilbe + fachrichtung + ":" + rolle + ":" + string.Join("+", aufgaben.Select(a => a.Kennung));

    /// <summary>Kennung lesen; null, wenn sie keine gueltige Probeklausur beschreibt.</summary>
    public static ProbeLauf? Lesen(string? kennung)
    {
        if (!IstKennung(kennung))
        {
            return null;
        }
        var teile = kennung![Vorsilbe.Length..].Split(':');
        if (teile.Length != 3 || teile[0].Length == 0 || teile[1] is not (EchtSaetze.Ap1 or EchtSaetze.B1 or EchtSaetze.B2))
        {
            return null;
        }
        var kennungen = teile[2].Split('+');
        return kennungen.Any(k => k.Length == 0) || kennungen.Distinct(StringComparer.Ordinal).Count() != kennungen.Length
            ? null : new ProbeLauf(teile[0], teile[1], kennungen);
    }

    /// <summary>
    /// Abnahmesatz 4: aus diesen Übungsaufgaben zieht die Probeklausur eines Teils: die neuen Übungsaufgaben der Sicht, sobald der
    /// Teil sie zeigt (<see cref="Uebung2026.Sichtbar"/>), sonst keine (dann ist „Starten“ ausgegraut, <see cref="Startbar"/>).
    /// </summary>
    public static IReadOnlyList<Uebungsaufgabe> Pool(IReadOnlyList<Uebungsaufgabe> uebungen, int alteVerbleibend, bool probe = false) =>
        Uebung2026.Sichtbar(uebungen.Count, alteVerbleibend, probe) ? uebungen : [];

    /// <summary>Strukturblatt 2026 Abschnitt 1 (Weisung P12-812, Nico 10.12.2026 21:04 MEZ): offene Bereiche immer 4 Aufgaben.</summary>
    public const int AufgabenJeLauf = 4;

    /// <summary>Strukturblatt 2026 Abschnitt 1: Summe genau 100 Punkte.</summary>
    public const int Summe = 100;

    /// <summary>
    /// P12-812 Abnahmesatz 3: „Starten“ nur, wenn es 4 Übungsaufgaben nach der Themenregel mit zusammen genau 100 Punkten gibt
    /// (sonst ausgegraut, nie still weniger oder mehr).
    /// </summary>
    public static bool Startbar(IReadOnlyList<Uebungsaufgabe> pool) => Kombinationen(pool) > 0;

    /// <summary>Die Übungsaufgaben je Thema, Themen in der Reihenfolge ihres ersten Auftretens (Reihenfolge der Datei).</summary>
    public static IReadOnlyList<IReadOnlyList<Uebungsaufgabe>> Themen(IReadOnlyList<Uebungsaufgabe> pool) =>
        [.. pool.GroupBy(a => a.Thema, StringComparer.Ordinal).Select(g => (IReadOnlyList<Uebungsaufgabe>)[.. g])];

    /// <summary>
    /// Erlaubte Themenwahlen (P12-812 Abnahmesatz 1) als Vielfachheit je Thema (Index in <see cref="Themen"/>): ab 4 Themen 4
    /// verschiedene; mit weniger Themen jedes Thema einmal und die fehlenden Plaetze mit verschiedenen Themen ein zweites Mal
    /// (FISI B2 mit 3 Themen: ein Thema zweimal).
    /// </summary>
    internal static IEnumerable<int[]> Themenwahlen(int themen)
    {
        if (themen == 0)
        {
            yield break;
        }
        var zusatz = Math.Max(0, AufgabenJeLauf - themen);
        var grund = themen >= AufgabenJeLauf ? 0 : 1;
        var auswahl = themen >= AufgabenJeLauf ? AufgabenJeLauf : zusatz;
        foreach (var teil in Teilmengen(themen, auswahl))
        {
            var wahl = Enumerable.Repeat(grund, themen).ToArray();
            foreach (var i in teil)
            {
                wahl[i]++;
            }
            yield return wahl;
        }
    }

    private static IEnumerable<int[]> Teilmengen(int n, int k)
    {
        if (k > n)
        {
            yield break;
        }
        var idx = Enumerable.Range(0, k).ToArray();
        while (true)
        {
            yield return [.. idx];
            var i = k - 1;
            while (i >= 0 && idx[i] == n - k + i)
            {
                i--;
            }
            if (i < 0)
            {
                yield break;
            }
            idx[i]++;
            for (var j = i + 1; j < k; j++)
            {
                idx[j] = idx[j - 1] + 1;
            }
        }
    }

    /// <summary>Zahl der Wege, aus den Aufgaben eines Themas k verschiedene mit Punktsumme s zu waehlen (Index s, 0..Summe).</summary>
    private static long[] Wege(IReadOnlyList<Uebungsaufgabe> aufgaben, int k)
    {
        var dp = new long[k + 1, Summe + 1];
        dp[0, 0] = 1;
        foreach (var a in aufgaben)
        {
            var p = a.Aufgabe.Punkte;
            for (var j = k; j >= 1; j--)
            {
                for (var s = Summe; s >= p; s--)
                {
                    dp[j, s] = checked(dp[j, s] + dp[j - 1, s - p]);
                }
            }
        }
        return [.. Enumerable.Range(0, Summe + 1).Select(s => dp[k, s])];
    }

    /// <summary>Zahl der 100er-Kombinationen einer Themenwahl (je Thema verschiedene Aufgaben, ungeordnet).</summary>
    private static long Kombinationen(IReadOnlyList<IReadOnlyList<Uebungsaufgabe>> themen, int[] wahl)
    {
        var summe = new long[Summe + 1];
        summe[0] = 1;
        for (var t = 0; t < themen.Count; t++)
        {
            if (wahl[t] == 0)
            {
                continue;
            }
            var w = Wege(themen[t], wahl[t]);
            var neu = new long[Summe + 1];
            for (var s = 0; s <= Summe; s++)
            {
                for (var x = 0; s + x <= Summe && summe[s] != 0; x++)
                {
                    neu[s + x] = checked(neu[s + x] + summe[s] * w[x]);
                }
            }
            summe = neu;
        }
        return summe[Summe];
    }

    /// <summary>P12-812 Abnahmesatz 3: alle 100er-Kombinationen eines Pools ueber alle erlaubten Themenwahlen (fuer Meldung und Tests).</summary>
    public static long Kombinationen(IReadOnlyList<Uebungsaufgabe> pool)
    {
        var themen = Themen(pool);
        return Themenwahlen(themen.Count).Aggregate(0L, (n, wahl) => checked(n + Kombinationen(themen, wahl)));
    }

    /// <summary>
    /// P12-812 (Nico 21:04 MEZ „genau nach dem Strukturblatt“): immer 4 Aufgaben mit zusammen genau 100 Punkten, Punkte nie
    /// umgerechnet. Themenwahl per Zufall, Themen der zuletzt gezogenen Probeklausur nachrangig (ueber mehrere Laeufe kommt jedes
    /// dran); je Wahl gleich verteilt eine Kombination mit 100 Punkten, Aufgaben aus <paramref name="zuletzt"/> nur, wenn es ohne sie
    /// keine Kombination gibt. Keine Kombination: leere Liste (der Aufrufer startet nicht, die Zeile ist ausgegraut).
    /// </summary>
    public static IReadOnlyList<Uebungsaufgabe> Ziehen(IReadOnlyList<Uebungsaufgabe> pool, IReadOnlySet<string> zuletzt, Random zufall)
    {
        var themen = Themen(pool);
        // je Thema ohne die zuletzt gezogenen Aufgaben, solange das Thema andere hat
        var ohneZuletzt = themen.Select(t => t.Where(a => !zuletzt.Contains(a.Kennung)).ToList() is { Count: > 0 } neu
            ? (IReadOnlyList<Uebungsaufgabe>)neu : t).ToList();
        var zuletztThemen = themen.Select(t => t.Any(a => zuletzt.Contains(a.Kennung))).ToList();
        // Themenwahlen gemischt, dann die mit weniger zuletzt gezogenen Themen zuerst (stabil sortiert)
        var wahlen = Themenwahlen(themen.Count).OrderBy(_ => zufall.Next())
            .OrderBy(w => Enumerable.Range(0, w.Length).Sum(i => w[i] > 0 && zuletztThemen[i] ? 1 : 0)).ToList();
        foreach (var quelle in new[] { ohneZuletzt, themen })
        {
            foreach (var wahl in wahlen)
            {
                if (Kombinationen(quelle, wahl) > 0)
                {
                    return Waehlen(quelle, wahl, zufall);
                }
            }
        }
        return [];
    }

    /// <summary>Eine der 100er-Kombinationen der Themenwahl, jede gleich wahrscheinlich; Reihenfolge der Themen wie in der Datei.</summary>
    private static List<Uebungsaufgabe> Waehlen(IReadOnlyList<IReadOnlyList<Uebungsaufgabe>> themen, int[] wahl, Random zufall)
    {
        var genutzt = Enumerable.Range(0, themen.Count).Where(t => wahl[t] > 0).ToList();
        var wege = genutzt.Select(t => Wege(themen[t], wahl[t])).ToList();
        // rest[i][s]: Wege, mit den Themen i.. genau s Punkte zu erreichen
        var rest = new long[genutzt.Count + 1][];
        rest[genutzt.Count] = new long[Summe + 1];
        rest[genutzt.Count][0] = 1;
        for (var i = genutzt.Count - 1; i >= 0; i--)
        {
            rest[i] = new long[Summe + 1];
            for (var s = 0; s <= Summe; s++)
            {
                for (var x = 0; x <= s; x++)
                {
                    rest[i][s] = checked(rest[i][s] + wege[i][x] * rest[i + 1][s - x]);
                }
            }
        }
        var ergebnis = new List<Uebungsaufgabe>();
        var offen = Summe;
        for (var i = 0; i < genutzt.Count; i++)
        {
            var ziel = Gewichtet(Enumerable.Range(0, offen + 1).Select(x => wege[i][x] * rest[i + 1][offen - x]).ToList(), zufall);
            ergebnis.AddRange(Teilmenge(themen[genutzt[i]], wahl[genutzt[i]], ziel, zufall));
            offen -= ziel;
        }
        return ergebnis;
    }

    /// <summary>Index mit Wahrscheinlichkeit proportional zum Gewicht.</summary>
    private static int Gewichtet(IReadOnlyList<long> gewichte, Random zufall)
    {
        var wurf = zufall.NextInt64(gewichte.Sum());
        for (var i = 0; i < gewichte.Count; i++)
        {
            if (wurf < gewichte[i])
            {
                return i;
            }
            wurf -= gewichte[i];
        }
        throw new InvalidOperationException("Gewichte leer");
    }

    /// <summary>k verschiedene Aufgaben des Themas mit Punktsumme s, jede solche Auswahl gleich wahrscheinlich (Reihenfolge der Datei).</summary>
    private static List<Uebungsaufgabe> Teilmenge(IReadOnlyList<Uebungsaufgabe> aufgaben, int k, int s, Random zufall)
    {
        // ab[i][j, x]: Wege mit den Aufgaben i.. genau j Stueck und x Punkte
        var ab = new long[aufgaben.Count + 1][,];
        ab[aufgaben.Count] = new long[k + 1, s + 1];
        ab[aufgaben.Count][0, 0] = 1;
        for (var i = aufgaben.Count - 1; i >= 0; i--)
        {
            var p = aufgaben[i].Aufgabe.Punkte;
            ab[i] = (long[,])ab[i + 1].Clone();
            for (var j = 1; j <= k; j++)
            {
                for (var x = p; x <= s; x++)
                {
                    ab[i][j, x] = checked(ab[i][j, x] + ab[i + 1][j - 1, x - p]);
                }
            }
        }
        var gewaehlt = new List<Uebungsaufgabe>();
        int jr = k, xr = s;
        for (var i = 0; i < aufgaben.Count && jr > 0; i++)
        {
            var p = aufgaben[i].Aufgabe.Punkte;
            var mit = p <= xr ? ab[i + 1][jr - 1, xr - p] : 0;
            if (mit > 0 && zufall.NextInt64(ab[i][jr, xr]) < mit)
            {
                gewaehlt.Add(aufgaben[i]);
                jr--;
                xr -= p;
            }
        }
        return gewaehlt;
    }

    /// <summary>Kennungen der zuletzt gezogenen Probeklausur dieses Bereichs (AP1 gilt fuer alle Fachrichtungen); Verlauf neueste zuerst.</summary>
    public static HashSet<string> Zuletzt(IEnumerable<KlausurEintrag> verlauf, string fachrichtung, string rolle)
    {
        foreach (var e in verlauf)
        {
            if (IstProbe(e.Art) && e.Daten?[Schluessel] is JsonObject p && Json.Text(p["rolle"]) == rolle
                && (rolle == EchtSaetze.Ap1 || Json.Text(p["fachrichtung"]) == fachrichtung) && p["aufgaben"] is JsonArray liste)
            {
                return [.. liste.OfType<JsonObject>().Select(a => Json.Text(a["kennung"])).OfType<string>()];
            }
        }
        return new HashSet<string>(StringComparer.Ordinal);
    }

    /// <summary>Bereich (Minuten, Name) einer Probeklausur.</summary>
    public static Pruefungsbereich Bereich(ProbeLauf lauf) => Fachrichtung.Nach(lauf.Fachrichtung).Bereich(lauf.Rolle);

    // Verweise auf eine Anlage im Text: „Anlage 2“, „Anlagen 1 und 2“, „Zeile 9 der Anlage 2“
    private static readonly Regex AnlageVerweis = new(@"\bAnlagen?\s+[0-9]+(?:\s+(?:und|bis|oder|sowie)\s+[0-9]+)*", RegexOptions.CultureInvariant);
    private static readonly Regex Ziffern = new("[0-9]+", RegexOptions.CultureInvariant);

    /// <summary>Felder einer Antwort, die eine Anlage mit ihrer Nummer nennen (SQL-Datenbank, Skizzen-Vorlage, Schreibtischtest-Code).</summary>
    private static readonly string[] AntwortVerweise = ["datenbank", "vorlage", "code"];

    /// <summary>
    /// Abnahmesatz 2: die gezogenen Aufgaben als ein Satz. Aufgabe k behaelt alles, ihre Anlagen werden hinter die der Aufgaben davor
    /// nummeriert (Text, Verweise der Teilaufgaben und der Antworten mit), der Bezug eines Ersatzwerts zeigt auf Aufgabe k. Die
    /// Ausgangssituation nennt je Aufgabe ihre Firma und ihre Lage. Jede Aufgabe geht durch dieselbe Ladepruefung wie als Übung; null,
    /// wenn eine Aufgabe fehlt oder sich nicht laden laesst (dann wird die offene Probeklausur beendet, nie still verkuerzt).
    /// </summary>
    public static EchtSatz? Bauen(string? kennung, UebungBestand bestand, EchtZeitfrage zeitfrage)
    {
        if (Lesen(kennung) is not { } lauf)
        {
            return null;
        }
        var aufgaben = new List<EchtAufgabe>();
        var anlagen = new List<EchtAnlage>();
        var ausgang = new List<string>();
        var firmen = new List<string>();
        var themen = new List<string>();
        string? aufbau = null;
        foreach (var k in lauf.Kennungen)
        {
            if (bestand.Aufgabe(k) is not { } uebung || bestand.Roh(k) is not { } roh)
            {
                return null;
            }
            var nr = aufgaben.Count + 1;
            var neu = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var a in roh["anlagen"] as JsonArray ?? [])
            {
                if (Json.Text(a?["nr"]) is { } alt)
                {
                    neu[alt] = (anlagen.Count + neu.Count + 1).ToString(CultureInfo.InvariantCulture);
                }
            }
            Umnummern(roh, neu);
            EchtSatz einzeln;
            try
            {
                einzeln = EchtSaetze.UebungSatz(k, uebung.Fachrichtung, uebung.Bereich, uebung.Thema, roh, EchtSaetze.Format);
            }
            catch (EchtLadefehler)
            {
                return null;
            }
            var aufgabe = einzeln.Aufgaben[0];
            aufgaben.Add(aufgabe with
            {
                Teile = [.. aufgabe.Teile.Select(t => t.ErsatzBezug is { Length: > 1 } b && b[0] == '1'
                    ? t with { ErsatzBezug = nr.ToString(CultureInfo.InvariantCulture) + b[1..] } : t)],
            });
            anlagen.AddRange(einzeln.Anlagen);
            ausgang.Add(Beschriftungen.Einsetzen(EchtTexte.ProbeAusgangKopf, nr, einzeln.Firma));
            ausgang.AddRange(einzeln.Ausgangssituation);
            firmen.Add(einzeln.Firma);
            themen.Add(uebung.Thema);
            aufbau ??= einzeln.Aufbau;
        }
        var bereich = Bereich(lauf);
        return new EchtSatz(kennung!, lauf.Rolle == EchtSaetze.Ap1 ? EchtSaetze.Alle : lauf.Fachrichtung, lauf.Rolle,
            string.Join(" · ", firmen), bereich.Minuten, ausgang, aufgaben, anlagen, zeitfrage)
        {
            Aufbau = aufbau,
            Themen = themen,
        };
    }

    /// <summary>Anlagen-Nummern einer Übungsaufgabe (Rohdaten) umschreiben: Nummer, Verweise der Teilaufgaben und Antworten, Text.</summary>
    private static void Umnummern(JsonObject roh, IReadOnlyDictionary<string, string> neu)
    {
        if (neu.All(p => p.Key == p.Value))
        {
            return;
        }
        Texte(roh, neu);
        foreach (var a in (roh["anlagen"] as JsonArray ?? []).OfType<JsonObject>())
        {
            Tauschen(a, "nr", neu);
        }
        foreach (var t in (roh["aufgabe"]?["teile"] as JsonArray ?? []).OfType<JsonObject>())
        {
            if (t["anlagen"] is JsonArray verweise)
            {
                for (var i = 0; i < verweise.Count; i++)
                {
                    if (Json.Text(verweise[i]) is { } v && neu.TryGetValue(v, out var n))
                    {
                        verweise[i] = n;
                    }
                }
            }
            if (t["antwort"] is JsonObject antwort)
            {
                foreach (var feld in AntwortVerweise)
                {
                    Tauschen(antwort, feld, neu);
                }
            }
        }
    }

    private static void Tauschen(JsonObject o, string feld, IReadOnlyDictionary<string, string> neu)
    {
        if (o[feld] is JsonValue w && w.GetValueKind() == JsonValueKind.String && neu.TryGetValue(w.GetValue<string>(), out var n))
        {
            o[feld] = n;
        }
    }

    /// <summary>„Anlage n“ in jedem Text (auch Lösung, Hinweise, Ausgangssituation und Anlagen) auf die neue Nummer.</summary>
    private static void Texte(JsonNode? knoten, IReadOnlyDictionary<string, string> neu)
    {
        switch (knoten)
        {
            case JsonObject o:
                foreach (var (name, wert) in o.ToList())
                {
                    if (wert is JsonValue v && v.GetValueKind() == JsonValueKind.String)
                    {
                        o[name] = Ersetzen(v.GetValue<string>(), neu);
                    }
                    else
                    {
                        Texte(wert, neu);
                    }
                }
                break;
            case JsonArray l:
                for (var i = 0; i < l.Count; i++)
                {
                    if (l[i] is JsonValue v && v.GetValueKind() == JsonValueKind.String)
                    {
                        l[i] = Ersetzen(v.GetValue<string>(), neu);
                    }
                    else
                    {
                        Texte(l[i], neu);
                    }
                }
                break;
        }
    }

    internal static string Ersetzen(string text, IReadOnlyDictionary<string, string> neu) => AnlageVerweis.Replace(text,
        m => Ziffern.Replace(m.Value, z => neu.TryGetValue(z.Value, out var n) ? n : z.Value));

    /// <summary>Abnahmesatz 3: Ergebnis ohne Note, dazu Fachrichtung, Bereich und je Aufgabe Kennung, Punkte, Hoechstpunkte.</summary>
    public static EchtErgebnis Ergebnis(EchtSatz satz, EchtErgebnis ergebnis)
    {
        var lauf = Lesen(satz.Kennung) ?? throw new InvalidOperationException("keine Probeklausur: " + satz.Kennung);
        var liste = new JsonArray();
        for (var i = 0; i < lauf.Kennungen.Count; i++)
        {
            var (_, erreicht, hoechst) = ergebnis.Aufgaben[i];
            liste.Add(new JsonObject { ["kennung"] = lauf.Kennungen[i], ["erreicht"] = erreicht, ["hoechst"] = hoechst });
        }
        var daten = ergebnis.Daten.DeepClone().AsObject();
        daten[Schluessel] = new JsonObject
        {
            ["fachrichtung"] = lauf.Fachrichtung,
            ["rolle"] = lauf.Rolle,
            ["hoechst"] = ergebnis.Aufgaben.Sum(a => a.Hoechst),
            ["aufgaben"] = liste,
        };
        return ergebnis with { Note = "", Daten = daten };
    }

    /// <summary>Abnahmesatz 3: jede Aufgabe einer gebuchten Probeklausur als Ergebnis einer Übung (Kennung, Punkte, Zeit).</summary>
    public static IEnumerable<(string Kennung, UebungErgebnis Ergebnis)> Aufgaben(KlausurEintrag eintrag)
    {
        if (!IstProbe(eintrag.Art) || eintrag.Daten?[Schluessel]?["aufgaben"] is not JsonArray liste)
        {
            yield break;
        }
        foreach (var a in liste.OfType<JsonObject>())
        {
            if (Json.Text(a["kennung"]) is { } k && Json.Zahl(a["erreicht"]) is { } erreicht && Json.Zahl(a["hoechst"]) is { } hoechst && hoechst > 0)
            {
                yield return (k, new UebungErgebnis((int)erreicht, (int)hoechst, eintrag.Zeit));
            }
        }
    }

    /// <summary>Bereich und Hoechstpunkte einer gebuchten Probeklausur (Verlauf); null bei fremden oder kaputten Daten.</summary>
    public static (Pruefungsbereich Bereich, int Hoechst)? Angaben(JsonNode? daten) =>
        daten?[Schluessel] is JsonObject p && Json.Text(p["rolle"]) is EchtSaetze.Ap1 or EchtSaetze.B1 or EchtSaetze.B2
            && Json.Zahl(p["hoechst"]) is { } h
            ? (Fachrichtung.Nach(Json.Text(p["fachrichtung"])).Bereich(Json.Text(p["rolle"])!), (int)h) : null;
}
