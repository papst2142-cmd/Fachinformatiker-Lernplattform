using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Lernplattform.Core.Pruefung.Echt;

/// <summary>Ein Attribut im relationalen Modell: Name, Teil des Primaerschluessels, Fremdschluessel auf Tabelle (leer = keiner).</summary>
public sealed record EchtRelAttribut(string Name, bool Pk, string Fk);

/// <summary>Eine Tabelle (Relation) im relationalen Modell.</summary>
public sealed record EchtRelTabelle(string Name, IReadOnlyList<EchtRelAttribut> Attribute);

/// <summary>Eine Datenreihe im Achsen-Diagramm.</summary>
public sealed record EchtAchsenReihe(string Name, IReadOnlyList<double> Werte);

/// <summary>Musterloesung eines Achsen-Diagramms: Art, Achsentitel, Einheit, Kategorien, Reihen.</summary>
public sealed record EchtAchsenDiagramm(string Art, string XTitel, string YTitel, string Einheit, IReadOnlyList<string> Kategorien,
    IReadOnlyList<EchtAchsenReihe> Reihen);

/// <summary>Antwortform "achsen": erlaubte Arten, Muster, Toleranz und automatische Punkte fuer die Werte.</summary>
public sealed record EchtAchsen(IReadOnlyList<string> Arten, EchtAchsenDiagramm Muster, double Toleranz, int PunkteWerte);

/// <summary>Antwortform "skizze": Hintergrund (leer, kaestchen, anlage), Vorlage (Anlagen-Nummer) und Musterloesung als Text.</summary>
public sealed record EchtSkizze(string Hintergrund, string? Vorlage, IReadOnlyList<string> Muster);

/// <summary>Ein Teilnehmer im Sequenzdiagramm (Akteur oder Objekt), von links nach rechts.</summary>
public sealed record EchtTeilnehmer(string Id, string Typ, string Text);

/// <summary>Eine Nachricht im Sequenzdiagramm (von oben nach unten).</summary>
public sealed record EchtNachricht(string Von, string Nach, string Text, string Typ);

/// <summary>Ein kombiniertes Fragment (alt, opt, loop) ueber die Nachrichten <paramref name="Von"/> bis <paramref name="Bis"/> (ab 0).</summary>
public sealed record EchtFragment(string Typ, string Bedingung, int Von, int Bis, int? SonstAb, string SonstBedingung);

/// <summary>Sequenzdiagramm (Muster oder Vorgabe).</summary>
public sealed record EchtSequenz(IReadOnlyList<EchtTeilnehmer> Teilnehmer, IReadOnlyList<EchtNachricht> Nachrichten, IReadOnlyList<EchtFragment> Fragmente);

/// <summary>
/// Format 7 (Pruefung 2026, Format-Blatt L-A-01 Abschnitte 6.1, 6.3, 6.4, 6.7): Lesen und Pruefen der Antwortformen
/// relationales Modell, Achsen-Diagramm, Skizzenflaeche und des Sequenzdiagramms. Jede Regelverletzung ist ein
/// <see cref="EchtLadefehler"/> mit klarer Meldung.
/// </summary>
public static class EchtFormen2026
{
    public const string Relational = "relational";
    public const string Achsen = "achsen";
    public const string Skizze = "skizze";
    public const string Sequenz = "sequenz";

    public static readonly IReadOnlyList<string> AchsenArten = ["saeulen", "linie", "balken"];
    public static readonly IReadOnlyList<string> Hintergruende = ["leer", "kaestchen", "anlage"];
    public static readonly IReadOnlyList<string> TeilnehmerTypen = ["akteur", "objekt"];
    public static readonly IReadOnlyList<string> NachrichtTypen = ["synchron", "asynchron", "antwort", "erzeugen"];
    public static readonly IReadOnlyList<string> FragmentTypen = ["alt", "opt", "loop"];
    public const int NameLaenge = 40;

    // ---- relationales Modell ---------------------------------------------------------------------------------------------

    /// <summary>Tabellen lesen; <paramref name="vollstaendig"/> = Musterloesung (jede Tabelle mit Primaerschluessel, Fremdschluessel vorhanden).</summary>
    public static IReadOnlyList<EchtRelTabelle> Tabellen(JsonNode? k, string wo, bool vollstaendig)
    {
        if (k is not JsonArray l || l.Count == 0 || l.Count > 8 || l.Any(x => x is not JsonObject))
        {
            throw new EchtLadefehler(wo + ": 1 bis 8 Tabellen");
        }
        var tabellen = l.Cast<JsonObject>().Select(t =>
        {
            var name = Name(t["name"], wo + " Tabelle");
            if (t["attribute"] is not JsonArray al || al.Count == 0 || al.Count > 12 || al.Any(x => x is not JsonObject))
            {
                throw new EchtLadefehler(wo + " Tabelle " + name + ": 1 bis 12 Attribute");
            }
            var attribute = al.Cast<JsonObject>().Select(x => new EchtRelAttribut(Name(x["name"], wo + " Tabelle " + name + " Attribut"),
                x["pk"] is JsonValue p && p.TryGetValue<bool>(out var ja) && ja, Text(x["fk"]) ?? "")).ToList();
            Eindeutig(attribute.Select(x => x.Name), wo + " Tabelle " + name, "Attribut");
            return new EchtRelTabelle(name, attribute);
        }).ToList();
        Eindeutig(tabellen.Select(t => t.Name), wo, "Tabelle");
        foreach (var t in tabellen)
        {
            if (vollstaendig && !t.Attribute.Any(x => x.Pk))
            {
                throw new EchtLadefehler(wo + ": Tabelle " + t.Name + " hat keinen Primärschlüssel");
            }
            if (vollstaendig && t.Attribute.FirstOrDefault(x => x.Fk.Length > 0 && tabellen.All(z => z.Name != x.Fk)) is { } ins)
            {
                throw new EchtLadefehler(wo + ": Fremdschlüssel " + t.Name + "." + ins.Name + " zeigt auf die Tabelle " + ins.Fk + ", die es nicht gibt");
            }
        }
        return tabellen;
    }

    /// <summary>Die Vorgabe ist ein Teil des Musters: jede Tabelle der Vorgabe steht im Muster, mit gleichen Attributen (gleicher PK/FK).</summary>
    public static void VorgabeTeilVomMuster(IReadOnlyList<EchtRelTabelle> vorgabe, IReadOnlyList<EchtRelTabelle> muster, string wo)
    {
        foreach (var t in vorgabe)
        {
            var m = muster.FirstOrDefault(x => x.Name == t.Name) ?? throw new EchtLadefehler(wo + ": Tabelle " + t.Name + " der Vorgabe fehlt im Muster");
            if (t.Attribute.FirstOrDefault(a => !m.Attribute.Contains(a)) is { } fremd)
            {
                throw new EchtLadefehler(wo + ": Attribut " + t.Name + "." + fremd.Name + " der Vorgabe steht nicht gleich im Muster");
            }
        }
    }

    /// <summary>Hinweise zu einem eigenen Modell (keine Punkte, nur Hilfe): Tabelle ohne Primaerschluessel, Fremdschluessel ins Leere.</summary>
    public static IEnumerable<string> Hinweise(IReadOnlyList<EchtRelTabelle> eigen)
    {
        foreach (var t in eigen)
        {
            if (!t.Attribute.Any(a => a.Pk))
            {
                yield return "Tabelle " + t.Name + " hat keinen Primärschlüssel";
            }
            foreach (var a in t.Attribute.Where(a => a.Fk.Length > 0 && eigen.All(x => x.Name != a.Fk)))
            {
                yield return "Fremdschlüssel " + t.Name + "." + a.Name + " zeigt ins Leere (" + a.Fk + ")";
            }
        }
    }

    /// <summary>Darstellung wie in der Pruefung: Kunde(KundenNr [PK], Name, VertreterNr [FK Vertreter]).</summary>
    public static string Darstellung(EchtRelTabelle t) => t.Name + "(" + string.Join(", ", t.Attribute.Select(a =>
        a.Name + (a.Pk && a.Fk.Length > 0 ? " [PK, FK " + a.Fk + "]" : a.Pk ? " [PK]" : a.Fk.Length > 0 ? " [FK " + a.Fk + "]" : ""))) + ")";

    // ---- Achsen-Diagramm -------------------------------------------------------------------------------------------------

    public static EchtAchsen AchsenLesen(JsonObject a, string wo, int punkte)
    {
        var arten = a["arten"] is JsonArray al ? al.Select(x => Text(x) ?? "").ToList() : [];
        if (arten.Count == 0 || arten.Any(x => !AchsenArten.Contains(x)) || arten.Distinct().Count() != arten.Count)
        {
            throw new EchtLadefehler(wo + ": \"arten\" nur aus saeulen, linie, balken, jede einmal");
        }
        if (a["muster"] is not JsonObject m)
        {
            throw new EchtLadefehler(wo + ": \"muster\" fehlt");
        }
        var art = Text(m["art"]) ?? "";
        if (!arten.Contains(art))
        {
            throw new EchtLadefehler(wo + ": die Art des Musters steht nicht in \"arten\"");
        }
        var kategorien = m["kategorien"] is JsonArray kl ? kl.Select(x => Text(x) is { Length: > 0 } s ? s : throw new EchtLadefehler(wo + ": leere Kategorie")).ToList() : [];
        if (kategorien.Count is < 2 or > 12)
        {
            throw new EchtLadefehler(wo + ": 2 bis 12 Kategorien");
        }
        if (m["reihen"] is not JsonArray rl || rl.Count is < 1 or > 4 || rl.Any(x => x is not JsonObject))
        {
            throw new EchtLadefehler(wo + ": 1 bis 4 Reihen");
        }
        var reihen = rl.Cast<JsonObject>().Select(r =>
        {
            var name = Text(r["name"]) is { Length: > 0 } n ? n : throw new EchtLadefehler(wo + ": Reihe ohne Namen");
            var werte = r["werte"] is JsonArray wl ? wl.Select(w => w is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.TryGetValue<double>(out var d)
                ? d : throw new EchtLadefehler(wo + ": Reihe " + name + ": Wert ist keine Zahl")).ToList() : [];
            if (werte.Count != kategorien.Count)
            {
                throw new EchtLadefehler(wo + ": Reihe " + name + " hat nicht so viele Werte wie Kategorien");
            }
            return new EchtAchsenReihe(name, werte);
        }).ToList();
        var muster = new EchtAchsenDiagramm(art, Pflicht(m, "x_titel", wo), Pflicht(m, "y_titel", wo), Text(m["einheit"]) ?? "", kategorien, reihen);
        var toleranz = a["toleranz"] is null ? 0 : a["toleranz"] is JsonValue t && t.GetValueKind() == JsonValueKind.Number && t.TryGetValue<double>(out var tt) && tt >= 0
            ? tt : throw new EchtLadefehler(wo + ": \"toleranz\" muss eine Zahl ab 0 sein");
        var pw = a["punkte_werte"] is JsonValue p && p.GetValueKind() == JsonValueKind.Number && p.TryGetValue<int>(out var pi) && pi >= 1 && pi <= punkte
            ? pi : throw new EchtLadefehler(wo + ": \"punkte_werte\" muss eine ganze Zahl von 1 bis zu den Punkten des Teils sein");
        return new EchtAchsen(arten, muster, toleranz, pw);
    }

    /// <summary>Werte automatisch: anteilig nach richtigen Werten (innerhalb der Toleranz), abgerundet.</summary>
    public static int AchsenWerte(EchtAchsen a, IReadOnlyList<IReadOnlyList<double?>> eingabe)
    {
        var alle = a.Muster.Reihen.Sum(r => r.Werte.Count);
        var richtig = 0;
        for (var r = 0; r < a.Muster.Reihen.Count && r < eingabe.Count; r++)
        {
            var soll = a.Muster.Reihen[r].Werte;
            for (var i = 0; i < soll.Count && i < eingabe[r].Count; i++)
            {
                if (eingabe[r][i] is { } w && Math.Abs(w - soll[i]) <= a.Toleranz + 1e-9)
                {
                    richtig++;
                }
            }
        }
        return a.PunkteWerte * richtig / alle;
    }

    // ---- Skizzenflaeche --------------------------------------------------------------------------------------------------

    public static EchtSkizze SkizzeLesen(JsonObject a, string wo, IReadOnlyList<EchtAnlage> anlagen)
    {
        var hintergrund = Text(a["hintergrund"]) ?? "leer";
        if (!Hintergruende.Contains(hintergrund))
        {
            throw new EchtLadefehler(wo + ": \"hintergrund\" ist leer, kaestchen oder anlage");
        }
        var vorlage = Text(a["vorlage"]);
        if ((hintergrund == "anlage") != (vorlage is not null))
        {
            throw new EchtLadefehler(wo + ": \"vorlage\" (Anlagen-Nummer) gehört genau zum Hintergrund \"anlage\"");
        }
        if (vorlage is not null && anlagen.All(x => x.Nr != vorlage))
        {
            throw new EchtLadefehler(wo + ": Vorlage " + vorlage + " ist keine Anlage des Satzes");
        }
        var muster = a["muster"] is JsonArray ml ? ml.Select(x => Text(x) is { Length: > 0 } s ? s : throw new EchtLadefehler(wo + ": leere Musterzeile")).ToList() : [];
        if (muster.Count == 0)
        {
            throw new EchtLadefehler(wo + ": die Musterlösung (\"muster\") braucht mindestens eine Zeile");
        }
        return new EchtSkizze(hintergrund, vorlage, muster);
    }

    // ---- Sequenzdiagramm -------------------------------------------------------------------------------------------------

    public static EchtSequenz SequenzLesen(JsonNode? k, string wo)
    {
        if (k is not JsonObject d)
        {
            throw new EchtLadefehler(wo + " fehlt");
        }
        if (Text(d["art"]) != Sequenz)
        {
            throw new EchtLadefehler(wo + ": Art muss \"sequenz\" sein");
        }
        if (d["teilnehmer"] is not JsonArray tl || tl.Count is < 2 or > 8 || tl.Any(x => x is not JsonObject))
        {
            throw new EchtLadefehler(wo + ": 2 bis 8 Teilnehmer");
        }
        var teilnehmer = tl.Cast<JsonObject>().Select(t =>
        {
            var id = Pflicht(t, "id", wo);
            var typ = Text(t["typ"]) ?? "";
            if (!TeilnehmerTypen.Contains(typ))
            {
                throw new EchtLadefehler(wo + ": Teilnehmer " + id + ": Typ ist akteur oder objekt");
            }
            return new EchtTeilnehmer(id, typ, Kurz(Pflicht(t, "text", wo), wo));
        }).ToList();
        Eindeutig(teilnehmer.Select(t => t.Id), wo, "Teilnehmer");
        var ids = teilnehmer.Select(t => t.Id).ToHashSet(StringComparer.Ordinal);
        var nl = d["nachrichten"] as JsonArray ?? [];
        if (nl.Count > 20 || nl.Any(x => x is not JsonObject))
        {
            throw new EchtLadefehler(wo + ": höchstens 20 Nachrichten");
        }
        var nachrichten = nl.Cast<JsonObject>().Select((n, i) =>
        {
            var von = Pflicht(n, "von", wo);
            var nach = Pflicht(n, "nach", wo);
            var typ = Text(n["typ"]) ?? "";
            if (!ids.Contains(von) || !ids.Contains(nach))
            {
                throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: Nachricht {i}: Teilnehmer {von} oder {nach} gibt es nicht"));
            }
            if (!NachrichtTypen.Contains(typ))
            {
                throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: Nachricht {i}: Typ ist synchron, asynchron, antwort oder erzeugen"));
            }
            return new EchtNachricht(von, nach, Kurz(Text(n["text"]) ?? "", wo), typ);
        }).ToList();
        var fl = d["fragmente"] as JsonArray ?? [];
        var fragmente = fl.Select(f => f as JsonObject ?? throw new EchtLadefehler(wo + ": Fragment ist kein Objekt")).Select((f, i) =>
        {
            var typ = Text(f["typ"]) ?? "";
            if (!FragmentTypen.Contains(typ))
            {
                throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: Fragment {i}: Typ ist alt, opt oder loop"));
            }
            int Stelle(string name) => f[name] is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.TryGetValue<int>(out var x) && x >= 0 && x < nachrichten.Count
                ? x : throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: Fragment {i}: \"{name}\" muss eine Nachrichtennummer von 0 bis {nachrichten.Count - 1} sein"));
            var von = Stelle("von");
            var bis = Stelle("bis");
            int? sonst = f["sonst_ab"] is null ? null : Stelle("sonst_ab");
            if (bis < von || (sonst is { } s && (s <= von || s > bis)) || (sonst is not null) != (typ == "alt"))
            {
                throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture,
                    $"{wo}: Fragment {i}: von ≤ bis, und nur \"alt\" hat einen Sonst-Teil (sonst_ab zwischen von und bis)"));
            }
            return new EchtFragment(typ, Pflicht(f, "bedingung", wo), von, bis, sonst, Text(f["sonst_bedingung"]) ?? "");
        }).ToList();
        for (var i = 0; i < fragmente.Count; i++)
        {
            for (var j = i + 1; j < fragmente.Count; j++)
            {
                var (a, b) = (fragmente[i], fragmente[j]);
                var getrennt = a.Bis < b.Von || b.Bis < a.Von;
                var drin = (a.Von <= b.Von && b.Bis <= a.Bis) || (b.Von <= a.Von && a.Bis <= b.Bis);
                if (!getrennt && !drin)
                {
                    throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: Fragmente {i} und {j} überlappen sich"));
                }
            }
        }
        return new EchtSequenz(teilnehmer, nachrichten, fragmente);
    }

    /// <summary>Die Vorgabe ist der Anfang des Musters: gleiche erste Teilnehmer und gleiche erste Nachrichten, keine Fragmente.</summary>
    public static void SequenzVorgabe(EchtSequenz vorgabe, EchtSequenz muster, string wo)
    {
        if (vorgabe.Teilnehmer.Count > muster.Teilnehmer.Count || vorgabe.Teilnehmer.Where((t, i) => t != muster.Teilnehmer[i]).Any()
            || vorgabe.Nachrichten.Count > muster.Nachrichten.Count || vorgabe.Nachrichten.Where((n, i) => n != muster.Nachrichten[i]).Any()
            || vorgabe.Fragmente.Count > 0)
        {
            throw new EchtLadefehler(wo + ": die Vorgabe muss der Anfang des Musters sein (gleiche erste Teilnehmer und Nachrichten, ohne Fragmente)");
        }
        if (muster.Nachrichten.Count == vorgabe.Nachrichten.Count)
        {
            throw new EchtLadefehler(wo + ": das Muster hat keine Nachricht mehr als die Vorgabe");
        }
    }

    // ---- kleine Lesehilfen -----------------------------------------------------------------------------------------------

    private static string Kurz(string s, string wo) => s.Length <= NameLaenge ? s
        : throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: Text „{s}“ länger als {NameLaenge} Zeichen"));

    private static string Name(JsonNode? n, string wo) => Text(n) is { Length: > 0 } s && s.Length <= NameLaenge && s.Trim() == s ? s
        : throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"{wo}: Name fehlt, ist länger als {NameLaenge} Zeichen oder hat Leerzeichen am Rand"));

    private static string Pflicht(JsonObject o, string name, string wo) =>
        Text(o[name]) is { Length: > 0 } s ? s : throw new EchtLadefehler(wo + ": \"" + name + "\" fehlt oder ist leer");

    private static void Eindeutig(IEnumerable<string> namen, string wo, string was)
    {
        var gesehen = new HashSet<string>(StringComparer.Ordinal);
        if (namen.FirstOrDefault(n => !gesehen.Add(n)) is { } doppelt)
        {
            throw new EchtLadefehler(wo + ": " + was + " " + doppelt + " doppelt");
        }
    }

    private static string? Text(JsonNode? k) => k is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;
}
