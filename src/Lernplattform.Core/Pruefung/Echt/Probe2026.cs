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
/// <item>„Starten“ zieht je Thema des Bereichs (AP1 ohne WiSo) eine Übungsaufgabe der Sicht per Zufall; die Aufgaben der zuletzt
/// gezogenen Probeklausur desselben Bereichs werden gemieden, solange das Thema andere hat (<see cref="Ziehen"/>).</item>
/// <item>Ablauf, Uhr (Minuten des Bereichs), Anlagen, Abgabe, Selbstbewertung und Ergebnisseite wie beim echten Format: die Aufgaben
/// werden zu einem Satz zusammengesetzt (<see cref="Bauen"/>, Anlagen fortlaufend nummeriert), der im Ablauf der Pruefung laeuft.</item>
/// <item>Eigene Art <see cref="Art"/> ohne Note, nicht im Gesamtergebnis; jede Aufgabe zaehlt als bearbeitete Übung ueber ihre
/// Kennung (<see cref="Aufgaben"/>, gelesen von <see cref="Uebung2026.Letzte"/>).</item>
/// <item>Ohne Übungen im Bereich ist „Starten“ ausgegraut (<see cref="Themen"/> = 0).</item>
/// <item>Minuten = Pruefungszeit des Bereichs, Aufgaben = Zahl der Themen mit Übungen.</item>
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

    /// <summary>Abnahmesatz 4: „Starten“ nur mit mindestens einem Thema mit Übungen.</summary>
    public static bool Startbar(IReadOnlyList<Uebungsaufgabe> pool) => pool.Count > 0;

    /// <summary>Die Übungsaufgaben je Thema, Themen in der Reihenfolge ihres ersten Auftretens (Reihenfolge der Datei).</summary>
    public static IReadOnlyList<IReadOnlyList<Uebungsaufgabe>> Themen(IReadOnlyList<Uebungsaufgabe> pool) =>
        [.. pool.GroupBy(a => a.Thema, StringComparer.Ordinal).Select(g => (IReadOnlyList<Uebungsaufgabe>)[.. g])];

    /// <summary>
    /// Abnahmesatz 1: je Thema eine Aufgabe per Zufall; Aufgaben aus <paramref name="zuletzt"/> nur, wenn das Thema keine andere hat.
    /// </summary>
    public static IReadOnlyList<Uebungsaufgabe> Ziehen(IReadOnlyList<Uebungsaufgabe> pool, IReadOnlySet<string> zuletzt, Random zufall)
    {
        var gezogen = new List<Uebungsaufgabe>();
        foreach (var thema in Themen(pool))
        {
            var neu = thema.Where(a => !zuletzt.Contains(a.Kennung)).ToList();
            var kandidaten = neu.Count > 0 ? neu : [.. thema];
            gezogen.Add(kandidaten[zufall.Next(kandidaten.Count)]);
        }
        return gezogen;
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
