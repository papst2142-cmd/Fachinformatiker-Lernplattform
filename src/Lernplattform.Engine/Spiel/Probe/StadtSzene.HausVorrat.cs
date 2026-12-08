using System.Collections.Concurrent;
using System.Numerics;
using System.Security.Cryptography;
using System.Text;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.54.0 (Weisung P12-693 Abschnitt 3, Hausbau schneller): Vorrat fertiger Hausnetze im laufenden Programm. Ein Hausnetz mit
/// gleichem Schluessel (<see cref="StadtSzene"/>, HausSchluessel: der ganze Stand des Netzes nach dem Einsetzen der Teile und
/// Modelle und jede weitere Eingabe der Schritte danach) wird nicht noch einmal gerechnet, sondern aus seinem Abbild kopiert
/// (neue Szene nach Bank oder Zuhause, Kacheln, Lichtkarte, Werkzeug-Ansichten). Im Programm eingeschaltet (<see cref="An"/>),
/// in Tests nur mit <see cref="AnFuerTests"/> (AsyncLocal, Sammelliste 307) und nie, solange eine Gegenprobe laeuft; die
/// Schalter der Tests (*FuerTests) setzt kein Test zugleich mit dem Vorrat.
/// </summary>
public static class HausVorrat
{
    private static readonly ConcurrentDictionary<string, Netz.Abbild> Netze = new(StringComparer.Ordinal);
    private static readonly AsyncLocal<bool> AnTest = new();
    private static long _bytes;
    private static int _treffer;
    private static int _neu;

    /// <summary>Hoechstens so viele Bytes im Vorrat; darueber beginnt er leer (alle Jahreszeiten von Stadt 1 passen hinein).</summary>
    public const long GrenzeBytes = 96L * 1024 * 1024;

    /// <summary>Im Programm (Lernplattform und Werkzeug) beim Start eingeschaltet.</summary>
    public static bool An { get; set; }

    /// <summary>Nur Tests (AsyncLocal): Vorrat fuer diesen Ablauf einschalten.</summary>
    public static bool AnFuerTests { get => AnTest.Value; set => AnTest.Value = value; }

    /// <summary>Vorrat benutzen? (eingeschaltet und keine Gegenprobe abgeschaltet)</summary>
    internal static bool Aktiv => (An || AnTest.Value || SammlerTest.Value is not null) && Gegenprobe.OhneFuerTests is null;

    /// <summary>Netze aus dem Vorrat seit dem Start (bzw. seit <see cref="Leeren"/>).</summary>
    public static int Treffer => _treffer;

    /// <summary>Neu gerechnete und gemerkte Netze (Formen, ohne die fertigen Netze der zweiten Stufe) seit dem Start (bzw. seit <see cref="Leeren"/>).</summary>
    public static int Neu => _neu;

    /// <summary>Anzahl der gemerkten Netze.</summary>
    public static int Anzahl => Netze.Count;

    /// <summary>Alles vergessen (Tests, Wechsel der Grafik).</summary>
    public static void Leeren()
    {
        Netze.Clear();
        Interlocked.Exchange(ref _bytes, 0);
        Interlocked.Exchange(ref _treffer, 0);
        Interlocked.Exchange(ref _neu, 0);
        Interlocked.Exchange(ref _ausDatei, 0);
    }

    /// <summary>
    /// Weisung H-01 Punkt 1a: Quelle der Vorrat-Datei (<see cref="HausVorratDatei"/>, fertige Hausnetze von Stadt 1), vom Programm
    /// beim Start gesetzt; gelesen beim ersten Holen. null = ohne Datei.
    /// </summary>
    public static Func<byte[]?>? DateiQuelle
    {
        get => _dateiQuelle;
        set
        {
            _dateiQuelle = value;
            _datei = new Lazy<HausVorratDatei?>(() => value?.Invoke() is { } b ? HausVorratDatei.Lesen(b) : null);
        }
    }

    private static Func<byte[]?>? _dateiQuelle;
    private static Lazy<HausVorratDatei?> _datei = new(() => null);
    private static readonly AsyncLocal<HausVorratDatei?> DateiTest = new();
    private static readonly AsyncLocal<Dictionary<string, Netz.Abbild>?> SammlerTest = new();
    private static int _ausDatei;

    /// <summary>Nur Tests (AsyncLocal): diese Vorrat-Datei statt der des Programms.</summary>
    public static HausVorratDatei? DateiFuerTests { get => DateiTest.Value; set => DateiTest.Value = value; }

    /// <summary>
    /// Nur Tests (AsyncLocal): jedes gebaute Hausnetz mit seinem Schluessel hierhin (zum Schreiben und Pruefen der Vorrat-Datei);
    /// solange gesetzt, holt der Bau nichts aus dem Vorrat und merkt sich nichts im Programm-Vorrat.
    /// </summary>
    internal static Dictionary<string, Netz.Abbild>? SammlerFuerTests { get => SammlerTest.Value; set => SammlerTest.Value = value; }

    /// <summary>Netze aus der Vorrat-Datei seit dem Start (bzw. seit <see cref="Leeren"/>).</summary>
    public static int AusDatei => _ausDatei;

    /// <summary>Die Vorrat-Datei des Programms (null ohne Quelle).</summary>
    public static HausVorratDatei? DateiDesProgramms => _datei.Value;

    internal static Netz? Holen(string schluessel)
    {
        if (SammlerTest.Value is not null)
        {
            return null;
        }
        if (!Netze.TryGetValue(schluessel, out var a))
        {
            if ((DateiTest.Value ?? _datei.Value)?.Holen(schluessel) is not { } ausDatei)
            {
                return null;
            }
            a = Netze.GetOrAdd(schluessel, ausDatei);
            Interlocked.Increment(ref _ausDatei);
        }
        Interlocked.Increment(ref _treffer);
        return Netz.AusAbbild(a);
    }

    internal static void Merken(string schluessel, Netz netz, bool fertig = false)
    {
        var a = netz.AbbildNehmen();
        if (SammlerTest.Value is { } sammler)
        {
            lock (sammler)
            {
                sammler[schluessel] = a;
            }
            return;
        }
        if (Interlocked.Read(ref _bytes) + a.Bytes > GrenzeBytes)
        {
            Netze.Clear();
            Interlocked.Exchange(ref _bytes, 0);
        }
        if (Netze.TryAdd(schluessel, a))
        {
            Interlocked.Add(ref _bytes, a.Bytes);
            if (!fertig)
            {
                Interlocked.Increment(ref _neu);
            }
        }
    }
}

public sealed partial class StadtSzene
{
    /// <summary>
    /// A 1.54.0: Schluessel eines Hausnetzes fuer den <see cref="HausVorrat"/> (SHA-256 als Text). Er enthaelt den ganzen Stand des
    /// Netzes nach dem Einsetzen der Teile und Modelle (darin stecken Teile, Modelle, Lage, Jahreszeitfarben, Fest-Deko, Glas und
    /// Leuchten) und jede weitere Eingabe der Schritte danach: Haus, nah/fern, Jahreszeit, Texturwahl, Fenster-Kaesten, Fassade vor
    /// dem Wegfaerben, Bereiche ohne Textur, Satteldaecher, Modellstuecke und Tueren am Haus (die Questgeber kommen nach dem Vorrat dazu).
    /// </summary>
    private string HausSchluessel(Netz netz, bool fern, List<(int Von, int Bis)> ohne, List<(int Von, int Bis)> sattel,
        List<(int Von, int Bis, string Name)> stueckListe, int eigeneBis, Vector3? fassade, (int Wand, int Ziegel) textur, bool eigeneFenster,
        List<StadtTuer> tueren)
    {
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        // A 1.54.0 (H-05 Schritt 2): ohne Hausnummer; das Netz steht in Hauskoordinaten, das Licht kommt nach dem Vorrat
        Text(h, "HausVorrat 3");
        Netz.Zahl(h, fern ? 1 : 0);
        Netz.Zahl(h, (int)Jahreszeit);
        var (wand, ziegel) = textur;
        Netz.Zahl(h, wand);
        Netz.Zahl(h, ziegel);
        Netz.Zahl(h, Texturen.Bitumen);
        Netz.Zahl(h, eigeneFenster ? 1 : 0);
        Netz.Zahl(h, fassade is null ? 0 : 1);
        Netz.Vektor(h, fassade ?? Vector3.Zero);
        Netz.Zahl(h, eigeneBis);
        Netz.Bereiche(h, ohne);
        Netz.Bereiche(h, sattel);
        Netz.Zahl(h, stueckListe.Count);
        foreach (var (von, bis, name) in stueckListe)
        {
            Netz.Zahl(h, von);
            Netz.Zahl(h, bis);
            Text(h, name);
        }
        Netz.Zahl(h, tueren.Count);
        foreach (var t in tueren)
        {
            Text(h, t.Ort);
            foreach (var v in (ReadOnlySpan<Vector2>)[t.Mitte, t.Aussen, t.WegAnfang, t.AnWand, t.Vorher ?? new Vector2(float.NaN)])
            {
                Netz.Zahl(h, BitConverter.SingleToInt32Bits(v.X));
                Netz.Zahl(h, BitConverter.SingleToInt32Bits(v.Y));
            }
            Netz.Zahl(h, (t.Modell ? 1 : 0) | (t.Windfang ? 2 : 0) | (t.Feld ? 4 : 0) | (t.VorherModell ? 8 : 0) | (t.Vorher is null ? 16 : 0));
            Netz.Zahl(h, BitConverter.SingleToInt32Bits(t.Hoehe));
            Netz.Zahl(h, BitConverter.SingleToInt32Bits(t.Hinten));
            Netz.Zahl(h, BitConverter.SingleToInt32Bits(t.Gerueckt));
        }
        // die Schalter der Tests (je Ablauf); im Programm alle aus. Ein Test mit Schalter bekommt nie ein Netz ohne Schalter.
        bool[] schalter =
        [
            Baupruefung.SucheAltFuerTests, Tuerfeld.MerkerAusFuerTests, Tuerfeld.SockelAltFuerTests, Tuerfeld.AltFuerTests,
            Netz.OhneZellenFuerTests, QuestgeberImPaketFuerTests, UnterseitenAltFuerTests, ZugHaltAltFuerTests,
            Jahreszeitfarben.DachUmfaerbenAltFuerTests, StadtTueren.SockelAltFuerTests, Netz.ObenAusWeltFuerTests, Netz.WegKurveAltFuerTests,
            ZugImFestnetzFuerTests, UferrandAusFuerTests, TexturenAusFuerTests, FensterAltFuerTests, ZiegelFuerTests, DachAltFuerTests,
            TexturAlteMarkenFuerTests, LichtDrehAltFuerTests, Gebaeudefarben.NurHaupttonFuerTests, StadtTueren.EigeneTuerAltFuerTests,
            StadtTueren.GlastuerAltFuerTests, StadtTueren.TuerblattAltFuerTests, StadtTueren.AbdeckenAltFuerTests,
            StadtTueren.TuerenWegAltFuerTests, StadtTueren.WeitereTuerenAltFuerTests, StadtTueren.FassadeAltFuerTests,
            StadtTueren.WeitereObenAltFuerTests, StadtTueren.WandDanebenAltFuerTests, StadtTueren.AufWandAltFuerTests,
            Fernform.BaumAltFuerTests, Dachregeln.EntwurfFarbenFuerTests, Dachregeln.VordachAusFuerTests, Nachtlicht.OhneStrasseAltFuerTests,
            StadtTueren.FlachAltFuerTests, LichtImBauFuerTests, WeltKoordinatenFuerTests, TexturenInHauskoordinatenFuerTests,
        ];
        Netz.Zahl(h, schalter.Length);
        foreach (var x in schalter)
        {
            Netz.Zahl(h, x ? 1 : 0);
        }
        netz.InSchluessel(h);
        return Convert.ToHexString(h.GetHashAndReset());
    }

    /// <summary>
    /// Weisung H-06: Schluessel des fertigen Hausnetzes (zweite Stufe des Vorrats): der Schluessel der Form, dazu der Ort des Hauses
    /// (r bitgenau; Texturen und Fensterbild rechnen in der Welt) und die Scheiben, die der Wuerfel ausschaltet. Gleich nur fuer
    /// dasselbe Haus am selben Ort mit demselben Licht (Werkzeug: Neubau nach einer Aenderung daneben; Spiel: Vorrat-Datei).
    /// </summary>
    private static string FertigSchluessel(string form, Vector3 r, List<int>? ausEcken)
    {
        using var h = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        Text(h, "HausVorrat 3 fertig");
        Text(h, form);
        Netz.Zahl(h, BitConverter.SingleToInt32Bits(r.X));
        Netz.Zahl(h, BitConverter.SingleToInt32Bits(r.Z));
        Netz.Zahl(h, ausEcken?.Count ?? -1);
        foreach (var e in (IEnumerable<int>?)ausEcken?.Order() ?? [])
        {
            Netz.Zahl(h, e);
        }
        return Convert.ToHexString(h.GetHashAndReset());
    }

    private static void Text(IncrementalHash h, string s)
    {
        var b = Encoding.UTF8.GetBytes(s);
        Netz.Zahl(h, b.Length);
        h.AppendData(b);
    }
}
