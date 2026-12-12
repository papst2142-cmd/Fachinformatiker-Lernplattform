using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Texte;
using Lernplattform.Core.Update;

namespace Lernplattform.Core.Pakete;

/// <summary>Kopf eines Inhaltspakets (paket.json, Format 1).</summary>
public sealed record PaketKopf(long Format, string Art, string Kennung, string Name, long Stand, string BrauchtApp, string Text,
    IReadOnlyDictionary<string, (string Sha256, long Groesse)> Dateien);

/// <summary>Ergebnis einer Pruefung: Kopf (gueltig) oder Grund (rot in der Liste, nie Absturz).</summary>
public sealed record PaketErgebnis(PaketKopf? Kopf, string? Grund)
{
    public bool Gut => Kopf is not null && Grund is null;

    /// <summary>Welle A 0.91.0: Inhalt eines gueltigen Fachrichtungs-Pakets (sonst null).</summary>
    public FachrichtungsInhalt? Lernen { get; init; }

    /// <summary>
    /// Welle A 1.5.0: nur bei <c>saetzeOffen</c> (Start der App): die Ladepruefung der Saetze, die noch laeuft (null = gut, sonst
    /// der Grund; dann ist das Paket rot wie bei <see cref="Paket.Pruefen"/> ohne diesen Schalter). Sonst null.
    /// </summary>
    public Task<string?>? SaetzeOffen { get; init; }
}

/// <summary>
/// Welle A 0.87.0 (Weisung P12-294, Plan P12-175 Abschnitte 1, 2, 6; Nico 1a 2a 3b 4a 5a): ein Inhaltspaket ist EINE Datei
/// <c>&lt;kennung&gt;_&lt;stand&gt;.fipaket</c> (ZIP, .NET kann es selbst) mit dem Kopf <c>paket.json</c> und den Dateien des
/// Inhalts (Art <c>stadt</c>: <c>stadt.fistadt</c>). Jede Datei steht mit SHA-256 und Groesse im Kopf; nichts Fremdes, nichts
/// fehlt. Das Feld <c>art</c> ist ab Format 1 Pflicht (Nico 3b: spaeter auch Lern-Pakete je Fachrichtung); eine unbekannte Art
/// ist ein klarer Grund (<see cref="PaketTexte.ArtUnbekannt"/>), nie ein Absturz. Neuere Formatnummer oder <c>braucht_app</c>
/// ueber der App = klarer Grund „Bitte die App aktualisieren“ (Formatregel wie bei den Stadt-Dateien).
/// </summary>
public static partial class Paket
{
    public const long Format = 1;
    public const string Endung = ".fipaket";
    public const string KopfDatei = "paket.json";
    public const string StadtDatei = "stadt.fistadt";
    public const string ArtStadt = "stadt";

    /// <summary>Welle A 0.91.0 (Weisung P12-300): Fachrichtungs-Paket (<see cref="FachrichtungsPaket"/>).</summary>
    public const string ArtLernen = "lernen";

    /// <summary>Arten, die diese App kennt: Staedte und seit A 0.91.0 Fachrichtungs-Pakete (Nico 3b, Weisung P12-300).</summary>
    public static readonly IReadOnlyList<string> Arten = [ArtStadt, ArtLernen];

    /// <summary>Pflichtdateien je Art.</summary>
    public static IReadOnlyList<string> Pflicht(string art) => art switch
    {
        ArtStadt => [StadtDatei],
        ArtLernen => [FachrichtungsPaket.LernenDatei, FachrichtungsPaket.SaetzeDatei],
        _ => [],
    };

    /// <summary>
    /// Kennungen, die zur App gehoeren (Stadt 1 bleibt immer in der App, Nico 4a). Seit A 0.89.0 auch <c>falschlieferung</c>:
    /// so heisst der Vorsatz der falsch gelieferten Ware im Spielstand (<see cref="Spiel.PaketQuests.IstPaketAufgabe"/>).
    /// Seit dem Unterbau der Spielaufgaben je Fachrichtung auch <c>si</c>, <c>ae</c>, <c>dpa</c>, <c>dv</c>: so heissen die
    /// Vorsaetze der Aufgaben einer Fachrichtung (<see cref="Spiel.FachrichtungsSpiel"/>).
    /// </summary>
    public static readonly IReadOnlyList<string> Reserviert = [AktiveFassung.Stadt1, Spiel.SpielDaten.Falschlieferung[..^1], "si", "ae", "dpa", "dv"];

    /// <summary>Hoechste Groesse eines Pakets (alle Dateien zusammen); schuetzt vor zu grossen oder gefaelschten Archiven.</summary>
    public const long HoechstGroesse = 512L * 1024 * 1024;

    [GeneratedRegex(@"^[a-z][a-z0-9_]{1,31}\z", RegexOptions.CultureInvariant)]
    private static partial Regex KennungMuster();

    [GeneratedRegex(@"^([a-z][a-z0-9_]{1,31})_([1-9][0-9]{0,8})\.fipaket\z", RegexOptions.CultureInvariant)]
    private static partial Regex DateiMuster();

    public static bool KennungGueltig(string? kennung) => kennung is not null && KennungMuster().IsMatch(kennung);

    /// <summary>Dateiname eines Pakets.</summary>
    public static string Dateiname(string kennung, long stand) => kennung + "_" + stand + Endung;

    /// <summary>Kennung und Stand aus einem Dateinamen <c>&lt;kennung&gt;_&lt;stand&gt;.fipaket</c>, sonst null.</summary>
    public static (string Kennung, long Stand)? AusDateiname(string name) =>
        DateiMuster().Match(name) is { Success: true } m ? (m.Groups[1].Value, long.Parse(m.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture)) : null;

    /// <summary>
    /// Liest alle Dateien eines Archivs (hoechstens <see cref="HoechstGroesse"/> zusammen). Grund statt Ausnahme, wenn es
    /// kein lesbares Archiv ist, Namen mit Ordnern oder doppelt vorkommen.
    /// </summary>
    public static (Dictionary<string, byte[]>? Dateien, string? Grund) Entpacken(Stream archiv)
    {
        try
        {
            using var zip = new ZipArchive(archiv, ZipArchiveMode.Read, leaveOpen: true);
            var dateien = new Dictionary<string, byte[]>(StringComparer.Ordinal);
            // Fehlerpruefung P12-341 (Fund 2): Windows und macOS unterscheiden Gross-/Kleinschreibung in Dateinamen nicht.
            // Zwei Namen, die sich nur darin unterscheiden, landen dort in EINER Datei (die zweite ueberschreibt die erste),
            // obwohl beide einzeln geprueft wurden. Darum gilt ein solcher Name wie ein doppelter.
            var namen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long summe = 0;
            foreach (var eintrag in zip.Entries)
            {
                var name = eintrag.FullName;
                if (name.Length == 0 || name.Contains('/') || name.Contains('\\') || name is "." or ".." || UnterWindowsVerboten(name))
                {
                    return (null, PaketTexte.Format(PaketTexte.DateiFremd, name));
                }
                if (!namen.Add(name))
                {
                    return (null, PaketTexte.Format(PaketTexte.DateiFremd, name));
                }
                using var strom = eintrag.Open();
                using var puffer = new MemoryStream();
                var block = new byte[81920];
                int n;
                while ((n = strom.Read(block, 0, block.Length)) > 0)
                {
                    summe += n;
                    if (summe > HoechstGroesse)
                    {
                        return (null, PaketTexte.ZuGross);
                    }
                    puffer.Write(block, 0, n);
                }
                dateien[name] = puffer.ToArray();
            }
            return (dateien, null);
        }
        catch (Exception x) when (x is InvalidDataException or IOException or NotSupportedException or ArgumentException)
        {
            return (null, PaketTexte.KeinArchiv);
        }
    }

    /// <summary>Unter Windows reservierte Geraetenamen (jede Schreibweise, auch mit Endung, z. B. <c>nul.txt</c>).</summary>
    private static readonly HashSet<string> Geraetenamen = new(
        // dazu (selbst gefunden, strenger): COM0/LPT0 und die hochgestellten ¹ ² ³, die Windows ebenso reserviert
        ["CON", "PRN", "AUX", "NUL", .. Enumerable.Range(0, 10).Select(i => "COM" + i), .. Enumerable.Range(0, 10).Select(i => "LPT" + i),
            "COM¹", "COM²", "COM³", "LPT¹", "LPT²", "LPT³"],
        StringComparer.OrdinalIgnoreCase);

    /// <summary>
    /// Welle Fehlerpruefung Teil 2 (Weisung P12-345, Sammelliste 429): ein Dateiname, den Windows nicht speichern kann, gilt
    /// wie F2 als „Datei fremd“: reservierter Geraetename (<c>CON</c>, <c>PRN</c>, <c>AUX</c>, <c>NUL</c>, <c>COM0</c> bis
    /// <c>COM9</c>, <c>LPT0</c> bis <c>LPT9</c>, <c>COM¹</c> bis <c>COM³</c>, <c>LPT¹</c> bis <c>LPT³</c>, auch mit Endung), Punkt oder Leerzeichen am Ende, eines der Zeichen
    /// <c>&lt; &gt; : " | ? *</c> oder ein Steuerzeichen. Vorher galt so ein Paket als gut und scheiterte erst beim Speichern.
    /// </summary>
    internal static bool UnterWindowsVerboten(string name)
    {
        if (name.EndsWith('.') || name.EndsWith(' '))
        {
            return true;
        }
        foreach (var c in name)
        {
            if (c < 32 || c is '<' or '>' or ':' or '"' or '|' or '?' or '*')
            {
                return true;
            }
        }
        var punkt = name.IndexOf('.', StringComparison.Ordinal);
        var stamm = (punkt < 0 ? name : name[..punkt]).TrimEnd(' ');
        return Geraetenamen.Contains(stamm);
    }

    /// <summary>Prueft ein Paket-Archiv vollstaendig (Kopf, Prüfsummen, Inhalt); <paramref name="app"/> = Anzeige der App.</summary>
    public static PaketErgebnis PruefenArchiv(Stream archiv, string app, Inhalte.LernenOrdner? eingebaut = null)
    {
        var (dateien, grund) = Entpacken(archiv);
        return dateien is null ? new(null, grund) : Pruefen(dateien, app, eingebaut);
    }

    /// <summary>
    /// Prueft die Dateien eines Pakets (aus dem Archiv oder aus dem Ordner im Datenordner): Kopf, Format, Art, Kennung,
    /// <c>braucht_app</c>, jede Datei gegen SHA-256 und Groesse, keine fremde und keine fehlende Datei, Ladepruefung des Inhalts
    /// (Stadt: <see cref="StadtFassung.Lesen"/>; Fachrichtungs-Paket: Aufbau und „nur angehaengt“ gegenueber
    /// <paramref name="eingebaut"/>, den Inhalten der App; ohne Angabe gegenueber leeren Inhalten). Gibt den ersten Grund zurueck.
    /// </summary>
    public static PaketErgebnis Pruefen(IReadOnlyDictionary<string, byte[]> dateien, string app, Inhalte.LernenOrdner? eingebaut = null) =>
        Pruefen(dateien, app, eingebaut, false);

    /// <summary>
    /// Wie <see cref="Pruefen(IReadOnlyDictionary{string, byte[]}, string, Inhalte.LernenOrdner?)"/>; mit
    /// <paramref name="saetzeOffen"/> wartet ein Fachrichtungs-Paket nicht auf die Ladepruefung seiner Saetze, sondern gibt sie
    /// als <see cref="PaketErgebnis.SaetzeOffen"/> mit (Welle A 1.5.0, nur fuer den Start der App: die Inhalte werden schon
    /// gebildet und verworfen, wenn die Saetze durchfallen). Alle anderen Pruefungen sind gleich.
    /// </summary>
    public static PaketErgebnis Pruefen(IReadOnlyDictionary<string, byte[]> dateien, string app, Inhalte.LernenOrdner? eingebaut, bool saetzeOffen) =>
        Pruefen(dateien, app, eingebaut, saetzeOffen, null);

    /// <summary>
    /// Welle A 1.5.0 (Lauf 1193): wie oben; mit <paramref name="merker"/> entfallen bei einem Fachrichtungs-Paket, das mit dieser
    /// App schon ganz gut war (gleiche Pruefsummen), die Ladepruefung der Saetze und „nur angehaengt“ (gleiches Ergebnis, siehe
    /// <see cref="IPaketPruefMerker"/>); nach jeder ganzen, guten Pruefung wird es gemerkt.
    /// </summary>
    public static PaketErgebnis Pruefen(IReadOnlyDictionary<string, byte[]> dateien, string app, Inhalte.LernenOrdner? eingebaut, bool saetzeOffen,
        IPaketPruefMerker? merker)
    {
        if (!dateien.TryGetValue(KopfDatei, out var kopfBytes))
        {
            return new(null, PaketTexte.KopfFehlt);
        }
        JsonObject kopf;
        try
        {
            kopf = JsonNode.Parse(kopfBytes) as JsonObject ?? throw new JsonException();
        }
        catch (Exception x) when (x is JsonException or ArgumentException or InvalidOperationException)
        {
            return new(null, PaketTexte.KopfKaputt);
        }
        string Fehlt(string feld) => PaketTexte.Format(PaketTexte.FeldFehlt, feld);
        if (Zahl(kopf["format"]) is not { } format || format < 1)
        {
            return new(null, Fehlt("format"));
        }
        if (format > Format)
        {
            return new(null, PaketTexte.Format(PaketTexte.FormatNeu, format, Format));
        }
        if (Text(kopf["art"]) is not { Length: > 0 } art)
        {
            return new(null, Fehlt("art"));
        }
        if (!Arten.Contains(art))
        {
            return new(null, PaketTexte.ArtUnbekannt);
        }
        if (Text(kopf["kennung"]) is not { } kennung || !KennungGueltig(kennung))
        {
            return new(null, Fehlt("kennung"));
        }
        if (Reserviert.Contains(kennung))
        {
            return new(null, PaketTexte.Format(PaketTexte.KennungReserviert, kennung));
        }
        // Welle A 0.91.0: Art lernen nur mit Kennung lernen_ae/dpa/dv (seit A 1.30.0 auch lernen_si), und diese Kennungen nur mit Art lernen
        var fachrichtung = FachrichtungsPaket.FachrichtungAus(kennung);
        if ((art == ArtLernen) != (fachrichtung is not null) || (art != ArtLernen && kennung.StartsWith(FachrichtungsPaket.Praefix, StringComparison.Ordinal)))
        {
            return new(null, PaketTexte.Format(PaketTexte.KennungArt, kennung));
        }
        if (Text(kopf["name"]) is not { Length: > 0 and <= 40 } name || name.Trim() != name)
        {
            return new(null, Fehlt("name"));
        }
        if (Zahl(kopf["stand"]) is not { } stand || stand < 1)
        {
            return new(null, Fehlt("stand"));
        }
        if (Text(kopf["braucht_app"]) is not { } braucht || UpdateVersion.Lesen(braucht) is not { } brauchtVersion)
        {
            return new(null, Fehlt("braucht_app"));
        }
        if (UpdateVersion.Lesen(app) is { } appVersion && brauchtVersion.CompareTo(appVersion) > 0)
        {
            return new(null, PaketTexte.Format(PaketTexte.AppAlt, braucht));
        }
        var text = kopf["text"] is null ? "" : Text(kopf["text"]);
        if (text is null)
        {
            return new(null, Fehlt("text"));
        }
        if (kopf["dateien"] is not JsonObject liste || liste.Count == 0)
        {
            return new(null, Fehlt("dateien"));
        }
        var angaben = new Dictionary<string, (string, long)>(StringComparer.Ordinal);
        foreach (var (datei, angabe) in liste)
        {
            if (datei == KopfDatei || angabe is not JsonObject a || Text(a["sha256"]) is not { Length: 64 } sha || Zahl(a["groesse"]) is not { } groesse || groesse < 0)
            {
                return new(null, Fehlt("dateien"));
            }
            angaben[datei] = (sha, groesse);
        }
        foreach (var pflicht in Pflicht(art).Where(p => !angaben.ContainsKey(p)))
        {
            return new(null, PaketTexte.Format(PaketTexte.DateiFehlt, pflicht));
        }
        foreach (var (datei, (sha, groesse)) in angaben)
        {
            if (!dateien.TryGetValue(datei, out var inhalt))
            {
                return new(null, PaketTexte.Format(PaketTexte.DateiFehlt, datei));
            }
            if (inhalt.LongLength != groesse || !string.Equals(Convert.ToHexStringLower(SHA256.HashData(inhalt)), sha, StringComparison.Ordinal))
            {
                return new(null, PaketTexte.Format(PaketTexte.Pruefsumme, datei));
            }
        }
        if (dateien.Keys.FirstOrDefault(d => d != KopfDatei && !angaben.ContainsKey(d)) is { } fremd)
        {
            return new(null, PaketTexte.Format(PaketTexte.DateiFremd, fremd));
        }
        if (art == ArtStadt)
        {
            try
            {
                var stadt = StadtFassung.Lesen(dateien[StadtDatei]);
                // Welle A 0.89.0 (Weisung P12-297 W3-2): traegt die Stadt Kennung und Name eines Pakets, muss es dieses sein
                if (StadtPaket.Von(stadt.Stadtdaten) is { } sp && sp.Kennung != kennung)
                {
                    return new(null, PaketTexte.Format(PaketTexte.StadtAnderesPaket, sp.Kennung));
                }
            }
            catch (StadtbauFehler f)
            {
                return new(null, PaketTexte.Format(PaketTexte.StadtFehler, f.Funde.FirstOrDefault() ?? f.Message));
            }
            catch (Exception x) when (x is InvalidCastException or KeyNotFoundException or NullReferenceException or FormatException or OverflowException)
            {
                return new(null, PaketTexte.Format(PaketTexte.StadtFehler, x.Message));
            }
        }
        if (art == ArtLernen)
        {
            // Schluessel = gepruefte Pruefsummen der zwei Dateien: Lesen und „nur angehaengt“ rechnen je Inhalt nur einmal; U525 Schritt 7:
            // dazu die Pruefsumme von uebungen_2026.json (falls da), deren Ladepruefung ein bekanntes Paket seither auch auslaesst
            var schluessel = fachrichtung + ":" + stand + ":" + angaben[FachrichtungsPaket.LernenDatei].Item1 + angaben[FachrichtungsPaket.SaetzeDatei].Item1
                + (angaben.TryGetValue(Pruefung.Echt.Uebung2026.PaketDatei, out var uebungen) ? ":" + uebungen.Item1 : "");
            var bekannt = merker?.Bekannt(schluessel) == true;
            if (!bekannt)
            {
                // „nur angehaengt“ braucht die ganzen Listen der App: schon nebenher lesen, waehrend das Paket gelesen wird
                eingebaut?.GanzVorab();
            }
            var (inhalt, lernGrund, ladepruefung) = FachrichtungsPaket.LesenGemerkt(schluessel, dateien, fachrichtung!, stand, !bekannt);
            if (inhalt is null)
            {
                return new(null, lernGrund);
            }
            if (bekannt)
            {
                return new(new PaketKopf(format, art, kennung, name, stand, braucht, text, angaben), null)
                {
                    Lernen = inhalt,
                    SaetzeOffen = saetzeOffen ? ladepruefung : null,
                };
            }
            // wie bisher: ein Satz, der die Ladepruefung nicht besteht, macht das Paket rot (vor „nur angehaengt“)
            if (!saetzeOffen && ladepruefung.GetAwaiter().GetResult() is { } satzGrund)
            {
                return new(null, satzGrund);
            }
            if (FachrichtungsPaket.NurAngehaengt(inhalt, schluessel, eingebaut ?? Inhalte.LernenOrdner.Leer) is { } angehaengt)
            {
                return new(null, angehaengt);
            }
            if (merker is not null)
            {
                if (!saetzeOffen)
                {
                    merker.Merken(schluessel);
                }
                else
                {
                    // erst gemerkt, wenn auch die Saetze die Ladepruefung bestanden haben
                    _ = ladepruefung.ContinueWith(t =>
                    {
                        if (t.Status == TaskStatus.RanToCompletion && t.Result is null)
                        {
                            merker.Merken(schluessel);
                        }
                    }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
                }
            }
            return new(new PaketKopf(format, art, kennung, name, stand, braucht, text, angaben), null)
            {
                Lernen = inhalt,
                SaetzeOffen = saetzeOffen ? ladepruefung : null,
            };
        }
        return new(new PaketKopf(format, art, kennung, name, stand, braucht, text, angaben), null);
    }

    private static string? Text(JsonNode? wert) => wert is JsonValue v && v.GetValueKind() == JsonValueKind.String ? v.GetValue<string>() : null;

    private static long? Zahl(JsonNode? wert) =>
        wert is JsonValue v && v.GetValueKind() == JsonValueKind.Number && v.TryGetValue<long>(out var z) ? z : null;
}
