using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Pruefung.Echt;

/// <summary>Eine Übungsaufgabe im Format 2026: Kennung, Fachrichtung, Bereich (b1, b2), Thema, alte Stelle und der Satz zum Laufen.</summary>
/// <param name="Herkunft">Stelle der alten Übungsaufgabe in inhalte_csharp/lernen/szenarien_ap2.json (ab 0), die sie ersetzt; null = ganz neue
/// Aufgabe nach Strukturblatt (Feld <c>"neu": true</c>, P12-819), sie ersetzt nichts und hat keinen alten Lernstand.</param>
public sealed record Uebungsaufgabe(string Kennung, string Fachrichtung, string Bereich, string Thema, int? Herkunft, EchtSatz Satz)
{
    /// <summary>P12-819: ganz neue Aufgabe ohne alte Stelle.</summary>
    public bool Neu => Herkunft is null;

    public EchtAufgabe Aufgabe => Satz.Aufgaben[0];
}

/// <summary>Alle gueltigen Übungsaufgaben und jeder Fehler der Ladepruefung (nie still weggelassen).</summary>
public sealed record UebungBestand(IReadOnlyList<Uebungsaufgabe> Aufgaben, IReadOnlyList<EchtFehler> Fehler)
{
    public static readonly UebungBestand Leer = new([], []);

    /// <summary>Aufgaben eines Bereichs (b1, b2) einer Fachrichtung in der Reihenfolge der Datei.</summary>
    public IReadOnlyList<Uebungsaufgabe> Fuer(string fachrichtung, string bereich) =>
        [.. Aufgaben.Where(a => a.Fachrichtung == fachrichtung && a.Bereich == bereich)];

    /// <summary>
    /// P12-764 (Frage 3 = a): AP1-Übungsaufgaben fuer die Seite AP1 (ohne WiSo) oder den Teil WiSo (nur das Thema
    /// <see cref="Uebung2026.WisoThema"/>, dort standen die alten AP1-Szenarien zur Wirtschafts- und Sozialkunde).
    /// </summary>
    public IReadOnlyList<Uebungsaufgabe> FuerAp1(bool wiso) =>
        [.. Aufgaben.Where(a => a.Bereich == Uebung2026.Ap1Teil && (a.Thema == Uebung2026.WisoThema) == wiso)];

    public Uebungsaufgabe? Aufgabe(string? kennung) => Aufgaben.FirstOrDefault(a => a.Kennung == kennung);

    /// <summary>
    /// U525 Probeklausur (P12-802): liest eine Teil-Datei noch einmal (Rohdaten einer Aufgabe fuer <see cref="Probe2026.Bauen"/>);
    /// so bleibt nur der geladene Bestand im Speicher.
    /// </summary>
    public Func<string, byte[]?>? Quelle { get; init; }

    // zuletzt gelesene Teil-Datei (Name, Eintraege nach Kennung): eine Probeklausur liest so jede Datei nur einmal
    private (string Name, Dictionary<string, JsonObject> Eintraege)? _zuletzt;
    private readonly Lock _sperre = new();

    /// <summary>Rohdaten einer Aufgabe (eigene Kopie); null, wenn es sie, ihre Datei oder ihren Eintrag darin nicht gibt.</summary>
    public JsonObject? Roh(string kennung)
    {
        if (Quelle is null || Aufgabe(kennung) is not { } a)
        {
            return null;
        }
        var name = Uebung2026.DateiName(Uebung2026.TeilVon(a));
        lock (_sperre)
        {
            if (_zuletzt is not { } z || z.Name != name)
            {
                if (Quelle(name) is not { } datei)
                {
                    return null;
                }
                var eintraege = new Dictionary<string, JsonObject>(StringComparer.Ordinal);
                try
                {
                    foreach (var u in (JsonNode.Parse(datei)?["aufgaben"] as JsonArray ?? []).OfType<JsonObject>())
                    {
                        if (EchtSaetze.Text(u["kennung"]) is { } k)
                        {
                            eintraege.TryAdd(k, u);     // wie der Lader: die erste zaehlt (doppelte meldet die Ladepruefung)
                        }
                    }
                }
                catch (JsonException)
                {
                    return null;
                }
                _zuletzt = z = (name, eintraege);
            }
            return z.Eintraege.TryGetValue(kennung, out var roh) ? roh.DeepClone().AsObject() : null;
        }
    }

    /// <summary>Saetze fuer den Ablauf im echten Format (je Aufgabe ein Satz mit einer Aufgabe).</summary>
    public EchtBestand AlsSaetze() => new([.. Aufgaben.Select(a => a.Satz)], Fehler);
}

/// <summary>Letztes Ergebnis einer Übungsaufgabe (Punkte, Hoechstpunkte, Zeit „JJJJ-MM-TT hh:mm:ss“).</summary>
public sealed record UebungErgebnis(int Erreicht, int Hoechst, string Zeit);

/// <summary>Ein Eintrag der alten Form (scenario_events): Zeit, Stelle, gespeicherter Titel, richtig (null = nur angesehen).</summary>
public sealed record AlteFormEintrag(string Zeit, long Stelle, string Titel, bool? Richtig);

/// <summary>Stand der Übungsaufgaben eines Bereichs: bearbeitet, alle, Anteil der Punkte (ganze Prozent) und alte Form.</summary>
public sealed record UebungStand(int Bearbeitet, int Alle, int Prozent, int AlteForm);

/// <summary>
/// U525 U0 (Weisung P12-754, Entwurf v2 U525-04 woertlich, Plan U525-01/02): Übungsaufgaben im Format 2026.
/// <list type="bullet">
/// <item>Je Teil eine Datei <c>inhalte_csharp/lernen/uebungsaufgaben_2026_&lt;fr&gt;_&lt;b&gt;.json</c> (P12-760: ein Teil-Thread je Datei, keine
/// Ueberschneidung; nur angehaengt): {"format": 7, "aufgaben": [...]}, je Eintrag
/// "kennung" (z. B. dv_b1_u701), "fachrichtung", "bereich", "thema" (Thema des Bereichs), "herkunft" (Stelle der alten Aufgabe),
/// "firma", "ausgangssituation", "anlagen" und "aufgabe" (eine Pruefungsaufgabe, Ladepruefung wie im echten Format).</item>
/// <item>Ergebnis in der Tabelle „pruefungen“ unter der eigenen Art <see cref="Art"/> (ohne Note, nie im Verlauf der Pruefungen,
/// nie im Gesamtergebnis); die laufende Übung in einer eigenen Ablage (<see cref="Ablage"/>), damit eine Pruefung nie blockiert wird.</item>
/// <item>In einem Bereich erscheinen die neuen Aufgaben erst, wenn keine alte Übungsaufgabe dieses Bereichs mehr angeboten wird
/// (Plan U525-01 Abschnitt 3: „sobald alle 175 des Bereichs fertig sind“); vorher bleibt alles wie bisher.</item>
/// </list>
/// </summary>
public static class Uebung2026
{
    public const string Art = "uebung_2026";
    /// <summary>Teile mit eigener Datei (P12-760: je Fachrichtung und Bereich ein Teil-Thread, Dateikreise ohne Ueberschneidung; P12-764: FISI si_b1/si_b2 und AP1 dazu).</summary>
    public static readonly IReadOnlyList<string> Teile = ["ae_b1", "ae_b2", "dpa_b1", "dpa_b2", "dv_b1", "dv_b2", "si_b1", "si_b2", Ap1Teil];

    /// <summary>Name der Datei eines Teils ohne Endung (in <c>inhalte_csharp/lernen/</c>).</summary>
    public static string DateiName(string teil) => "uebungsaufgaben_2026_" + teil;

    /// <summary>Alle Teil-Dateien lesen; jede Aufgabe muss in der Datei ihres Teils stehen, Kennungen ueber alle Dateien einmalig.</summary>
    public static UebungBestand LadenAlle(Func<string, byte[]?> lesen) => Zusammen(Teile, teil => Laden(lesen(DateiName(teil)), teil), lesen);

    /// <summary>
    /// U525 (voller Lauf 1578, macOS „Fortschritt bis Werte und Abdeckung“): die Teile einer Sicht, also beide Bereiche der
    /// Fachrichtung <paramref name="fachrichtung"/> und AP1, in der Reihenfolge von <see cref="Teile"/>. Dashboard, Fortschritt und
    /// die Pruefungsteile brauchen nur diese; jede Kennung traegt ihren Teil (Ladepruefung „gehört nicht in die Datei“), darum
    /// zeigt die Teilmenge genau dieselben Aufgaben dieser Teile wie der ganze Bestand.
    /// </summary>
    public static IReadOnlyList<string> TeileDerSicht(string fachrichtung) =>
        [.. Teile.Where(t => t == Ap1Teil || t.StartsWith(fachrichtung + "_", StringComparison.Ordinal))];

    /// <summary>
    /// Geladene Teile (je Teil <paramref name="teil"/>, voll geprueft) zu einem Bestand zusammenfuehren: Fehler jedes Teils bleiben,
    /// eine Kennung zaehlt nur einmal (die erste, jede weitere ist der Fehler „Kennung doppelt“).
    /// </summary>
    public static UebungBestand Zusammen(IEnumerable<string> teile, Func<string, UebungBestand> teil, Func<string, byte[]?>? quelle)
    {
        var aufgaben = new List<Uebungsaufgabe>();
        var fehler = new List<EchtFehler>();
        var kennungen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var name in teile)
        {
            var einzeln = teil(name);
            fehler.AddRange(einzeln.Fehler);
            foreach (var a in einzeln.Aufgaben)
            {
                if (!kennungen.Add(a.Kennung))
                {
                    fehler.Add(new(a.Kennung, "Kennung doppelt"));
                    continue;
                }
                aufgaben.Add(a);
            }
        }
        return new(aufgaben, fehler) { Quelle = quelle };
    }

    /// <summary>U525 (Plan U525-11 Schritt 1): Datei der Übungsaufgaben im Fachrichtungs-Paket <c>lernen_&lt;fr&gt;</c>.</summary>
    public const string PaketDatei = "uebungen_2026.json";

    /// <summary>Teile mit eigener Datei, die im Paket ihrer Fachrichtung liegen (alle ausser AP1, die bleibt in der App).</summary>
    public static IReadOnlyList<string> PaketTeile(string fachrichtung) => [fachrichtung + "_b1", fachrichtung + "_b2"];

    /// <summary>Fachrichtung eines Teils, dessen Datei im Paket liegt (<c>ae_b1</c> -> <c>ae</c>), sonst null (AP1).</summary>
    public static string? PaketFachrichtung(string teil) =>
        teil != Ap1Teil && teil.IndexOf('_', StringComparison.Ordinal) is > 0 and var i ? teil[..i] : null;

    /// <summary>
    /// <c>uebungen_2026.json</c> eines Pakets lesen und ganz pruefen: <c>{"format": 1, "fachrichtung": fr, "teile": {"&lt;fr&gt;_b1":
    /// &lt;Teil-Datei&gt;, ...}}</c>; nur Teile dieser Fachrichtung, jede Teil-Datei ohne Ladefehler, Kennungen ueber die Teile einmalig.
    /// Ergebnis: Inhalt je Teil (wie die Teil-Datei) oder der erste Grund.
    /// </summary>
    public static (IReadOnlyDictionary<string, byte[]> Teile, string? Grund) PaketLesen(byte[] datei, string fachrichtung) =>
        PaketLesen(datei, fachrichtung, true);

    /// <summary>
    /// Wie oben; ohne <paramref name="ganz"/> entfallen die Ladepruefung jeder Aufgabe und der Kennungen (nur der Aufbau wird
    /// geprueft). U525 Schritt 7 (Messpunkt „Inhalte laden AE“): nur fuer ein Paket, dessen Dateien (Pruefsummen, auch dieser Datei)
    /// mit genau dieser App schon ganz geprueft und gut waren (<see cref="Pakete.IPaketPruefMerker"/>, wie die Saetze seit Lauf 1193);
    /// der Bestand der App laedt jede Aufgabe danach ohnehin mit Ladepruefung (<see cref="LadenAlle(Func{string, byte[]}, IReadOnlyDictionary{string, Pakete.FachrichtungsInhalt})"/>).
    /// </summary>
    public static (IReadOnlyDictionary<string, byte[]> Teile, string? Grund) PaketLesen(byte[] datei, string fachrichtung, bool ganz)
    {
        var leer = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        JsonObject? wurzel;
        try
        {
            wurzel = JsonNode.Parse(datei) as JsonObject;
        }
        catch (JsonException)
        {
            return (leer, "JSON");
        }
        if (wurzel is null || EchtSaetze.Ganz(wurzel["format"]) != 1)
        {
            return (leer, "format");
        }
        if (wurzel["fachrichtung"] is not JsonValue f || f.GetValueKind() != JsonValueKind.String || f.GetValue<string>() != fachrichtung)
        {
            return (leer, "fachrichtung");
        }
        if (wurzel["teile"] is not JsonObject teile || teile.Count == 0)
        {
            return (leer, "teile");
        }
        var erlaubt = PaketTeile(fachrichtung);
        var ergebnis = new Dictionary<string, byte[]>(StringComparer.Ordinal);
        var kennungen = new HashSet<string>(StringComparer.Ordinal);
        foreach (var (teil, inhalt) in teile)
        {
            if (!erlaubt.Contains(teil) || inhalt is not JsonObject)
            {
                return (leer, "teile." + teil);
            }
            var bytes = System.Text.Encoding.UTF8.GetBytes(inhalt.ToJsonString());
            if (!ganz)
            {
                ergebnis[teil] = bytes;
                continue;
            }
            var bestand = Laden(bytes, teil);
            if (bestand.Fehler is [var erster, ..])
            {
                return (leer, teil + ": " + erster.Kennung + ": " + erster.Meldung);
            }
            if (bestand.Aufgaben.Count == 0)
            {
                return (leer, "teile." + teil + ": keine Aufgabe");
            }
            foreach (var a in bestand.Aufgaben)
            {
                if (!kennungen.Add(a.Kennung))
                {
                    return (leer, a.Kennung + ": Kennung doppelt");
                }
            }
            ergebnis[teil] = bytes;
        }
        return (ergebnis, null);
    }

    /// <summary>
    /// U525 (Plan U525-11 Schritt 2): alle Teile laden, die Teile von FIAE, FIDP, FIDV und FISI NUR aus den geladenen Paketen
    /// (<paramref name="pakete"/>, Fachrichtung -> Inhalt), AP1 aus <paramref name="eingebaut"/> (die App bringt nur AP1 mit).
    /// </summary>
    public static UebungBestand LadenAlle(Func<string, byte[]?> eingebaut, IReadOnlyDictionary<string, Pakete.FachrichtungsInhalt> pakete) =>
        LadenAlle(name => DateiAus(name, eingebaut, pakete));

    /// <summary>Inhalt der Datei <paramref name="name"/> (ohne Endung) nach der Regel von <see cref="LadenAlle(Func{string, byte[]}, IReadOnlyDictionary{string, Pakete.FachrichtungsInhalt})"/>.</summary>
    public static byte[]? DateiAus(string name, Func<string, byte[]?> eingebaut, IReadOnlyDictionary<string, Pakete.FachrichtungsInhalt> pakete)
    {
        var praefix = DateiName("");
        if (name.StartsWith(praefix, StringComparison.Ordinal) && PaketFachrichtung(name[praefix.Length..]) is { } fr)
        {
            return pakete.TryGetValue(fr, out var paket) && paket.Uebungen.TryGetValue(name[praefix.Length..], out var datei) ? datei : null;
        }
        return eingebaut(name);
    }

    /// <summary>Schluessel der laufenden Übung in einstellungen.json (getrennt von der laufenden Pruefung).</summary>
    public const string Ablage = "laufende_uebung_2026";

    private static readonly Regex KennungMuster = new("^(?:(si|ae|dpa|dv)_(b1|b2)|(ap1))_u[0-9]{1,4}$", RegexOptions.CultureInvariant);

    /// <summary>
    /// P12-764 (Plan U525-07, Frage 3 = a): AP1 ist fuer alle Fachrichtungen gleich. Kennung <c>ap1_u&lt;n&gt;</c>, Feld "fachrichtung" =
    /// <see cref="Alle"/>, "bereich" = <c>ap1</c>, Herkunft = Stelle in <c>inhalte/szenarien_ap1.json</c>; Aufbau wie AP1 unveraendert
    /// (24 bis 26 Punkte, Formatblatt 2026 Abschnitt 3).
    /// </summary>
    public const string Ap1Teil = "ap1";

    /// <summary>Thema der AP1-Szenarien, die der Teil WiSo zeigt (TeilUeben.WisoAp1Szenarien).</summary>
    public const string WisoThema = "Wirtschafts- und Sozialkunde";

    /// <summary>Tabelle der alten Ergebnisse: AP1 in ap1_events, sonst scenario_events.</summary>
    public static string AlteTabelle(bool ap1) => ap1 ? "ap1_events" : "scenario_events";

    /// <summary>
    /// Lernstand-Stelle der ersetzten alten Aufgabe: FIAE/FIDP/FIDV hinter den bisherigen AP2-Szenarien (<paramref name="ap2Bisher"/>
    /// + Herkunft), FISI (bisherige Inhalte) und AP1 = Herkunft.
    /// </summary>
    public static long? Stelle(Uebungsaufgabe a, int ap2Bisher) => a.Herkunft is not { } h ? null
        : a.Fachrichtung is "ae" or "dpa" or "dv" ? ap2Bisher + h : h;

    /// <summary>Fachrichtung einer AP1-Übungsaufgabe (gilt fuer alle).</summary>
    public const string Alle = "alle";

    /// <summary>Teil einer Aufgabe (Name der Datei ohne Vorsilbe): <c>&lt;fr&gt;_&lt;b&gt;</c> oder <c>ap1</c>.</summary>
    public static string TeilVon(Uebungsaufgabe a) => a.Bereich == Ap1Teil ? Ap1Teil : a.Fachrichtung + "_" + a.Bereich;

    public static bool IstUebung(string? art) => art == Art;

    /// <summary>Datei lesen und pruefen; null = Datei fehlt (keine Aufgaben, kein Fehler).</summary>
    public static UebungBestand Laden(byte[]? datei, string? teil = null)
    {
        var Datei = (teil is null ? "uebungsaufgaben_2026" : DateiName(teil)) + ".json";
        if (datei is null)
        {
            return UebungBestand.Leer;
        }
        JsonObject? wurzel;
        try
        {
            wurzel = JsonNode.Parse(datei) as JsonObject;
        }
        catch (JsonException kaputt)
        {
            return new([], [new(Datei, "kein gültiges JSON: " + kaputt.Message)]);
        }
        if (wurzel is null)
        {
            return new([], [new(Datei, "die Datei ist kein Objekt mit \"format\" und \"aufgaben\"")]);
        }
        var format = EchtSaetze.Ganz(wurzel["format"]);
        if (format is null)
        {
            return new([], [new(Datei, "\"format\" fehlt")]);
        }
        if (format > EchtSaetze.Format)
        {
            return new([], [new(Datei, string.Create(CultureInfo.InvariantCulture,
                $"Format {format} ist neuer als dieses Programm (kennt Format {EchtSaetze.Format}); bitte das Programm aktualisieren"))]);
        }
        if (format < EchtSaetze.Format)
        {
            return new([], [new(Datei, string.Create(CultureInfo.InvariantCulture, $"Übungsaufgaben gibt es erst ab Format {EchtSaetze.Format}"))]);
        }
        if (wurzel["aufgaben"] is not JsonArray liste)
        {
            return new([], [new(Datei, "\"aufgaben\" ist keine Liste")]);
        }
        var aufgaben = new List<Uebungsaufgabe>();
        var fehler = new List<EchtFehler>();
        var herkunft = new HashSet<int>();
        for (var i = 0; i < liste.Count; i++)
        {
            var knoten = liste[i] as JsonObject;
            var kennung = EchtSaetze.Text(knoten?["kennung"]) ?? string.Create(CultureInfo.InvariantCulture, $"Übungsaufgabe Nr. {i + 1}");
            try
            {
                var eintrag = Eintrag(kennung, knoten ?? throw new EchtLadefehler("Eintrag ist kein Objekt"), format.Value, aufgaben, herkunft);
                if (teil is not null && TeilVon(eintrag) != teil)
                {
                    throw new EchtLadefehler("gehört nicht in die Datei " + Datei);
                }
                aufgaben.Add(eintrag);
            }
            catch (EchtLadefehler f)
            {
                fehler.Add(new(kennung, f.Message));
            }
            catch (Exception f) when (f is not OutOfMemoryException)
            {
                fehler.Add(new(kennung, "unerwarteter Fehler: " + f.Message));
            }
        }
        return new(aufgaben, fehler) { Quelle = _ => datei };
    }

    private static Uebungsaufgabe Eintrag(string kennung, JsonObject u, int format, List<Uebungsaufgabe> bisher, HashSet<int> herkunftBisher)
    {
        var treffer = KennungMuster.Match(kennung);
        if (!treffer.Success)
        {
            throw new EchtLadefehler("Kennung muss wie \"dv_b1_u701\" oder \"ap1_u12\" aufgebaut sein");
        }
        var fachrichtung = EchtSaetze.Pflicht(u, "fachrichtung");
        var bereich = EchtSaetze.Pflicht(u, "bereich");
        var ap1 = treffer.Groups[3].Success;
        if (ap1 ? fachrichtung != Alle || bereich != Ap1Teil : fachrichtung != treffer.Groups[1].Value || bereich != treffer.Groups[2].Value)
        {
            throw new EchtLadefehler("Fachrichtung und Bereich passen nicht zur Kennung");
        }
        if (bisher.Any(a => a.Kennung == kennung))
        {
            throw new EchtLadefehler("Kennung doppelt");
        }
        var thema = EchtSaetze.Pflicht(u, "thema");
        // P12-819 (Frage herkunft = b): eine ganz neue Aufgabe traegt "neu": true und KEINE herkunft; jede andere braucht die alte Stelle
        int? herkunft;
        if (u.ContainsKey("neu"))
        {
            if (u["neu"] is not JsonValue n || n.GetValueKind() != JsonValueKind.True)
            {
                throw new EchtLadefehler("\"neu\" darf nur true sein (sonst das Feld weglassen)");
            }
            if (u.ContainsKey("herkunft"))
            {
                throw new EchtLadefehler("eine neue Aufgabe (\"neu\": true) hat keine \"herkunft\"");
            }
            herkunft = null;
        }
        else
        {
            herkunft = EchtSaetze.Ganz(u["herkunft"]) is { } h && h >= 0 ? h
                : throw new EchtLadefehler("\"herkunft\" muss die Stelle der alten Übungsaufgabe sein (ganze Zahl ab 0) oder die Aufgabe ist \"neu\": true");
            if (!herkunftBisher.Add(herkunft.Value))
            {
                throw new EchtLadefehler(string.Create(CultureInfo.InvariantCulture, $"die alte Stelle {herkunft} ist schon ersetzt"));
            }
        }
        return new(kennung, fachrichtung, bereich, thema, herkunft, EchtSaetze.UebungSatz(kennung, fachrichtung, bereich, thema, u, format));
    }

    /// <summary>
    /// Zeigt ein Bereich die neuen Übungsaufgaben? Ja, wenn er welche hat und keine alte mehr angeboten wird; <paramref name="probe"/>
    /// (nur Start-Test und Fotos) zeigt sie auch neben den alten.
    /// </summary>
    public static bool Sichtbar(int neu, int alteVerbleibend, bool probe = false) => neu > 0 && (alteVerbleibend == 0 || probe);

    /// <summary>
    /// Letztes Ergebnis je Übungsaufgabe aus dem Verlauf (neueste zuerst). P12-802: eine gebuchte Probeklausur
    /// (<see cref="Probe2026.Art"/>) zaehlt fuer jede ihrer Aufgaben wie eine bearbeitete Übung.
    /// </summary>
    public static Dictionary<string, UebungErgebnis> Letzte(IEnumerable<KlausurEintrag> uebungen)
    {
        var letzte = new Dictionary<string, UebungErgebnis>(StringComparer.Ordinal);
        foreach (var e in uebungen)
        {
            if (IstUebung(e.Art) && e.Daten is JsonObject d && Json.Text(d["satz"]) is { } kennung && !letzte.ContainsKey(kennung)
                && d["themen"] is JsonObject themen && themen.Select(t => t.Value).OfType<JsonArray>().FirstOrDefault() is { Count: 2 } paar
                && Json.Zahl(paar[0]) is { } erreicht && Json.Zahl(paar[1]) is { } hoechst && hoechst > 0)
            {
                letzte[kennung] = new((int)erreicht, (int)hoechst, e.Zeit);
            }
            foreach (var (k, ergebnis) in Probe2026.Aufgaben(e))
            {
                letzte.TryAdd(k, ergebnis);
            }
        }
        return letzte;
    }

    /// <summary>Ganze Prozent (kaufmaennisch wie Python round: zur geraden Zahl bei .5).</summary>
    public static int Prozent(int erreicht, int hoechst) => hoechst <= 0 ? 0 : (int)Math.Round(erreicht * 100.0 / hoechst, MidpointRounding.ToEven);

    /// <summary>
    /// Stand eines Bereichs (Nico 4a: zaehlt in DEIN STAND): bearbeitete Aufgaben von allen, Anteil der Punkte ueber das letzte
    /// Ergebnis jeder bearbeiteten Aufgabe, dazu die Eintraege der alten Form.
    /// </summary>
    public static UebungStand Stand(IReadOnlyList<Uebungsaufgabe> aufgaben, IReadOnlyDictionary<string, UebungErgebnis> letzte, int alteForm)
    {
        var bearbeitet = aufgaben.Where(a => letzte.ContainsKey(a.Kennung)).Select(a => letzte[a.Kennung]).ToList();
        return new(bearbeitet.Count, aufgaben.Count, Prozent(bearbeitet.Sum(e => e.Erreicht), bearbeitet.Sum(e => e.Hoechst)), alteForm);
    }

    /// <summary>Alle Eintraege der alten Form an diesen Stellen (Lernstand-Stelle = Zahl der bisherigen Szenarien + Stelle), neueste zuerst.</summary>
    public static List<AlteFormEintrag> AlteForm(Lernstand lernstand, IReadOnlySet<long> stellen, bool ap1 = false)
    {
        var liste = new List<AlteFormEintrag>();
        if (stellen.Count == 0)
        {
            return liste;
        }
        foreach (var z in lernstand.Abfragen("SELECT timestamp, scenario_index, title, correct FROM " + AlteTabelle(ap1) + " ORDER BY timestamp DESC, rowid DESC"))
        {
            if (z[1] is long stelle && stellen.Contains(stelle))
            {
                liste.Add(new(Convert.ToString(z[0], CultureInfo.InvariantCulture) ?? "", stelle, z[2] as string ?? "",
                    z[3] is long r ? r != 0 : null));
            }
        }
        return liste;
    }

    /// <summary>
    /// Nur Start-Test und Tests: Probe mit der Übungsaufgabe DV-1 aus dem Entwurf U525-03/04 (Bereich 1 FIDV, alte Stelle 701);
    /// wird nie angeboten und nie gespeichert.
    /// </summary>
    public static byte[] ProbeDatei(bool ap1 = false)
    {
        // P12-764: AP1-Probe (dritte Aufgabe des ersten AP1-Satzes, Aufbau AP1) nur fuer Tests, Start-Test und Fotos
        using var strom = typeof(Uebung2026).Assembly.GetManifestResourceStream(
            ap1 ? "Lernplattform.Core.Pruefung.Echt.UebungProbeAp1.json" : "Lernplattform.Core.Pruefung.Echt.UebungProbe.json")!;
        using var puffer = new MemoryStream();
        strom.CopyTo(puffer);
        return puffer.ToArray();
    }

    /// <summary>Datum „TT.MM.JJJJ“ aus einer Zeit „JJJJ-MM-TT …“.</summary>
    public static string Tag(string zeit) => zeit.Length >= 10 ? zeit[8..10] + "." + zeit[5..7] + "." + zeit[..4] : zeit;
}
