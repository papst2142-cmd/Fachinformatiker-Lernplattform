using System.Buffers.Binary;
using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace Lernplattform.GodotTeil;

/// <summary>Warum ein Arkade-Paket (nicht) starten darf.</summary>
public enum ArkadeStatus
{
    /// <summary>Alles geprueft, das Paket darf geladen werden.</summary>
    Bereit,

    /// <summary>Kein Paket da: der Automat fragt nach dem Herunterladen.</summary>
    Fehlt,

    /// <summary>Pruefsumme, Kopf oder Inhaltsverzeichnis stimmen nicht: App aktualisieren oder Arkade-Bericht senden.</summary>
    Beschaedigt,

    /// <summary>Das Paket enthaelt Dateien ausserhalb seines eigenen Ordners oder will Dateien entfernen.</summary>
    FremdeDateien,

    /// <summary>Das Paket braucht eine neuere App.</summary>
    AppZuAlt,

    /// <summary>Ein anderer Stand laeuft schon in diesem Prozess: der neue gilt ab dem naechsten Start (GU-87 Frage 4a).</summary>
    ErstNachNeustart,
}

/// <summary>Kopf eines Arkade-Pakets (<c>arkade.json</c> neben <c>spiel.pck</c>).</summary>
public sealed record ArkadeKopf(string Kennung, string Titel, int Stand, string BrauchtApp, string Startszene, string Pruefsumme, IReadOnlyList<string> Erfolge);

/// <summary>Ergebnis der Pruefung: Status, Text fuer den Automaten, Kopf (soweit lesbar) und ein Grund fuers Protokoll.</summary>
public sealed record ArkadeBefund(ArkadeStatus Status, string Text, ArkadeKopf? Kopf, string Grund);

/// <summary>
/// Weisung ARK-2 (Meldung GU-87, Weg c): prueft ein Arkade-Paket, BEVOR Godot es laedt. Godot selbst meldet ein abgeschnittenes
/// <c>.pck</c> als geladen und laesst ein Paket Dateien der App ersetzen oder entfernen (gemessen in GU-87), darum hier der Reihe nach:
/// Kopf lesbar, App neu genug, SHA-256 gleich, jede Datei im eigenen Ordner <c>arkade/&lt;kennung&gt;/</c>. Ohne Godot, damit die Tests
/// es pruefen; geladen wird in <c>src/Arkade/ArkadeLader.cs</c>.
/// </summary>
public static class ArkadePaket
{
    public const string KopfDatei = "arkade.json";

    public const string InhaltDatei = "spiel.pck";

    /// <summary>
    /// Ordner, in die Godot beim Export umgewandelte Bilder und Szenen legt (Name mit Pruefwert des Quellpfads). Sie gehoeren zu den
    /// Dateien des eigenen Ordners und koennen mit <c>replaceFiles: false</c> nichts ersetzen.
    /// </summary>
    private static readonly string[] GodotAblage = [".godot/imported/", ".godot/exported/"];

    public const string TextFehlt = "Dieses Spiel ist noch nicht geladen. Jetzt herunterladen?";
    // A 1.68.4 (EE-W56c 3, Nico 30.12. 21:27 "ich kann ja nichts herunterladen"): kein Download moeglich, darum ein Satz, den man umsetzen kann
    public const string TextBeschaedigt = "Das Spielpaket ist beschädigt. Bitte die App aktualisieren oder unter „Problem melden“ auf „Bericht senden (Arkade-Spiele)“ tippen.";
    public const string TextFremd = "Das Spielpaket passt nicht zu dieser App und wird nicht geladen.";
    public const string TextAppAlt = "Dieses Spiel braucht die App ab Version {0}. Bitte die App aktualisieren.";
    public const string TextNeustart = "Die neue Fassung ist da. Sie gilt, sobald du das Spiel neu startest.";

    /// <summary>
    /// Prueft das Paket in <paramref name="ordner"/>. <paramref name="appVersion"/> wie „1.67.3“; <paramref name="geladenerStand"/> = Stand
    /// dieses Pakets, der in diesem Prozess schon geladen ist (null = keiner).
    /// </summary>
    public static ArkadeBefund Pruefen(string ordner, string kennung, string appVersion, int? geladenerStand = null)
    {
        var kopfPfad = Path.Combine(ordner, KopfDatei);
        var pfad = Path.Combine(ordner, InhaltDatei);
        if (!File.Exists(kopfPfad) || !File.Exists(pfad))
        {
            return new(ArkadeStatus.Fehlt, TextFehlt, null, "Datei fehlt");
        }
        ArkadeKopf kopf;
        try
        {
            kopf = KopfLesen(File.ReadAllText(kopfPfad));
        }
        catch (Exception e) when (e is JsonException or FormatException or IOException or UnauthorizedAccessException)
        {
            return new(ArkadeStatus.Beschaedigt, TextBeschaedigt, null, "Kopf: " + e.Message);
        }
        if (kopf.Kennung != kennung)
        {
            return new(ArkadeStatus.Beschaedigt, TextBeschaedigt, kopf, $"Kennung {kopf.Kennung} statt {kennung}");
        }
        if (!kopf.Startszene.StartsWith($"res://arkade/{kennung}/", StringComparison.Ordinal) || Ausbruch(kopf.Startszene["res://".Length..]))
        {
            return new(ArkadeStatus.FremdeDateien, TextFremd, kopf, "Startszene ausserhalb des eigenen Ordners: " + kopf.Startszene);
        }
        if (Version.Parse(kopf.BrauchtApp) > Version.Parse(appVersion))
        {
            return new(ArkadeStatus.AppZuAlt, string.Format(CultureInfo.InvariantCulture, TextAppAlt, kopf.BrauchtApp), kopf, "App " + appVersion);
        }
        if (geladenerStand is { } alt && alt != kopf.Stand)
        {
            return new(ArkadeStatus.ErstNachNeustart, TextNeustart, kopf, $"Stand {alt} laeuft, Stand {kopf.Stand} liegt bereit");
        }
        try
        {
            using var datei = File.OpenRead(pfad);
            var ist = Convert.ToHexStringLower(SHA256.HashData(datei));
            if (ist != kopf.Pruefsumme)
            {
                return new(ArkadeStatus.Beschaedigt, TextBeschaedigt, kopf, "Pruefsumme " + ist);
            }
            datei.Position = 0;
            if (Fremde(Verzeichnis(datei), kennung) is { Count: > 0 } fremd)
            {
                return new(ArkadeStatus.FremdeDateien, TextFremd, kopf, "fremd: " + string.Join(", ", fremd.Take(5)));
            }
        }
        catch (Exception e) when (e is IOException or FormatException or UnauthorizedAccessException)
        {
            return new(ArkadeStatus.Beschaedigt, TextBeschaedigt, kopf, "Inhalt: " + e.Message);
        }
        return new(ArkadeStatus.Bereit, "", kopf, "geprueft");
    }

    /// <summary>
    /// A 1.68.4 (EE-W56c): stimmt eine frische Kopie des Pakets? Groesse gleich <paramref name="laenge"/> (Quelle) und groesser 0, SHA-256
    /// gleich der Pruefsumme im Kopf <paramref name="kopfJson"/>. Rueckgabe null = stimmt, sonst der Grund fuers Protokoll.
    /// </summary>
    public static string? KopieStimmt(string pfad, long laenge, string kopfJson)
    {
        try
        {
            var kopf = KopfLesen(kopfJson);
            var ist = new FileInfo(pfad).Length;
            if (ist <= 0 || ist != laenge)
            {
                return $"Groesse {ist} statt {laenge}";
            }
            using var datei = File.OpenRead(pfad);
            var summe = Convert.ToHexStringLower(SHA256.HashData(datei));
            return summe == kopf.Pruefsumme ? null : "Pruefsumme " + summe;
        }
        catch (Exception e) when (e is JsonException or FormatException or IOException or UnauthorizedAccessException)
        {
            return e.GetType().Name + ": " + e.Message;
        }
    }

    /// <summary>Kopf lesen; fehlt etwas oder ist es leer: <see cref="FormatException"/>.</summary>
    public static ArkadeKopf KopfLesen(string json)
    {
        using var d = JsonDocument.Parse(json);
        var w = d.RootElement;
        if (w.ValueKind != JsonValueKind.Object)
        {
            throw new FormatException("kein Objekt");
        }
        var braucht = Text("braucht_app");
        if (!Version.TryParse(braucht, out _))
        {
            throw new FormatException("braucht_app unlesbar");
        }
        if (!w.TryGetProperty("stand", out var s) || s.ValueKind != JsonValueKind.Number || !s.TryGetInt32(out var stand) || stand < 1)
        {
            throw new FormatException("stand fehlt");
        }
        var erfolge = new List<string>();
        if (w.TryGetProperty("erfolge", out var liste))
        {
            if (liste.ValueKind != JsonValueKind.Array || liste.EnumerateArray().Any(e => e.ValueKind != JsonValueKind.String))
            {
                throw new FormatException("erfolge unlesbar");
            }
            erfolge.AddRange(liste.EnumerateArray().Select(e => e.GetString()!));
        }
        return new(Text("kennung"), Text("titel"), stand, braucht, Text("startszene"), Text("sha256"), erfolge);

        string Text(string name) => w.TryGetProperty(name, out var t) && t.ValueKind == JsonValueKind.String && t.GetString() is { Length: > 0 } text
            ? text
            : throw new FormatException(name + " fehlt");
    }

    /// <summary>Alle Eintraege, die nicht im eigenen Ordner liegen oder etwas entfernen wollen.</summary>
    public static List<string> Fremde(IEnumerable<(string Pfad, uint Merkmale)> eintraege, string kennung) =>
        [.. eintraege.Where(e => e.Merkmale != 0 || Ausbruch(e.Pfad)
            || !(e.Pfad.StartsWith($"arkade/{kennung}/", StringComparison.Ordinal) || GodotAblage.Any(o => e.Pfad.StartsWith(o, StringComparison.Ordinal))))
            .Select(e => e.Pfad)];

    private static bool Ausbruch(string pfad) => pfad.Contains('\\') || pfad.Split('/').Any(t => t is "" or "." or "..");

    /// <summary>
    /// Inhaltsverzeichnis eines Godot-Pakets (Format 2 bis 4: Kopf „GDPC“, Fassung, Godot-Version, Merkmale, Datenanfang, ab Format 3 der Ort des
    /// Verzeichnisses, dann je Datei Pfad, Ort, Groesse, MD5, Merkmale). Verschluesselt, unbekannt oder ueber das Dateiende
    /// hinaus: <see cref="FormatException"/>.
    /// </summary>
    public static List<(string Pfad, uint Merkmale)> Verzeichnis(Stream d)
    {
        if (!Lesen(4).AsSpan().SequenceEqual("GDPC"u8))
        {
            throw new FormatException("kein Godot-Paket");
        }
        var format = U32();
        if (format is < 2 or > 4)
        {
            throw new FormatException("Paketformat " + format);
        }
        _ = Lesen(12);
        var merkmale = U32();
        if ((merkmale & 1) != 0)
        {
            throw new FormatException("verschluesselt");
        }
        var daten = U64();
        if (format >= 3)
        {
            d.Position = Ort(U64());
        }
        else
        {
            _ = Lesen(64);
        }
        var anzahl = U32();
        if (anzahl > 100_000)
        {
            throw new FormatException("zu viele Dateien");
        }
        var liste = new List<(string, uint)>();
        for (var i = 0; i < anzahl; i++)
        {
            var laenge = U32();
            if (laenge > 4096)
            {
                throw new FormatException("Pfad zu lang");
            }
            var pfad = Encoding.UTF8.GetString(Lesen((int)laenge)).TrimEnd('\0');
            var ort = U64();
            var groesse = U64();
            _ = Lesen(16);
            var m = U32();
            if (m == 0 && (daten > (ulong)d.Length || ort > (ulong)d.Length || groesse > (ulong)d.Length || daten + ort + groesse > (ulong)d.Length))
            {
                throw new FormatException("Datei reicht ueber das Ende: " + pfad);
            }
            liste.Add((pfad.StartsWith("res://", StringComparison.Ordinal) ? pfad["res://".Length..] : pfad, m));
        }
        return liste;

        byte[] Lesen(int n)
        {
            var b = new byte[n];
            try
            {
                d.ReadExactly(b);
            }
            catch (EndOfStreamException)
            {
                throw new FormatException("abgeschnitten");
            }
            return b;
        }
        uint U32() => BinaryPrimitives.ReadUInt32LittleEndian(Lesen(4));
        ulong U64() => BinaryPrimitives.ReadUInt64LittleEndian(Lesen(8));
        long Ort(ulong o) => o <= (ulong)d.Length ? (long)o : throw new FormatException("Verzeichnis ausserhalb");
    }
}
