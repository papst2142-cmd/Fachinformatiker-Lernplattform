using System.Numerics;
using System.Runtime.CompilerServices;
using Lernplattform.Core.Daten;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Phase 7, W5 (Weisung P7-10, Frage 1a): die Figur aus Kenney Animated Characters 3
/// (characterMedium.fbx mit der Haut humanMaleA, im Wandler als "figur" gespeichert, feste Haltung).
/// Gefaerbt nach dem Aussehen wie in der Python-Linie (SKIN_COLORS, HAIR_COLORS, SHIRT_COLORS):
/// Hemd, Haut und Haare werden an ihrer Farbe im Modell erkannt und umgefaerbt, die Helligkeit des
/// Dreiecks bleibt (Schatten der Vorlage). Ursprung unten in der Mitte, Blick nach +z.
/// Ohne Grafik-Bibliothek die Kloetzchen-Figur aus W1.
/// </summary>
public static class Figur
{
    /// <summary>RING_COLORS: Kreis um die Spielfigur (<c>SpielBilder.KreisFarben</c> verweist hierher, Weisung P12-179).</summary>
    public static readonly IReadOnlyDictionary<string, string> KreisFarben = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        ["pink"] = "#F472B6", ["cyan"] = "#22D3EE", ["gruen"] = "#34D399", ["violett"] = "#A78BFA", ["orange"] = "#FB923C", ["gelb"] = "#FBBF24",
    };

    /// <summary>Name des Modells in modelle.bin.</summary>
    public const string Modell = "figur";

    /// <summary>Hoehe der Figur in der Stadt: 1,8 m im Massstab der Stadt (Nachtrag 1 zu P7-12, Wunsch 2; vorher 1,24 = 6,2 m).</summary>
    public const float StadtHoehe = 1.8f * StadtSzene.Meter;

    public static readonly IReadOnlyDictionary<string, string> Haut = new Dictionary<string, string>
    {
        ["hell"] = "#F5D0B5", ["mittel"] = "#D9A47E", ["oliv"] = "#B98A5E", ["dunkel"] = "#7A5238",
    };

    public static readonly IReadOnlyDictionary<string, string> Haare = new Dictionary<string, string>
    {
        ["schwarz"] = "#2B2233", ["braun"] = "#6B4226", ["blond"] = "#E8C872", ["rot"] = "#C2562E", ["grau"] = "#B8B4C4",
    };

    public static readonly IReadOnlyDictionary<string, string> Oberteil = new Dictionary<string, string>
    {
        ["cyan"] = "#22D3EE", ["pink"] = "#F472B6", ["violett"] = "#A78BFA", ["gruen"] = "#34D399", ["orange"] = "#FB923C",
    };

    /// <summary>Wozu ein Dreieck der Vorlage gehoert (nach Farbe und Hoehe im Modell).</summary>
    public enum Bereich
    {
        Sonst,
        Hemd,
        Haut,
        Haare,
        Hose,
        Schuhe,
    }

    /// <summary>Phase 8 W5 (Kaufhaus): ein getragenes Kleidungsstueck, Slot (oberteil, hose, schuhe, kopf), Form und Farbe.</summary>
    public sealed record Stueck(string Slot, string Form, string Farbe);

    /// <summary>
    /// Hemd: blaugrau (Blau deutlich ueber Rot, hell) zwischen Huefte und Hals; Haut: Rot deutlich
    /// ueber Blau und hell; Haare: dunkel ueber Kinnhoehe. Hoehen relativ zur Modellhoehe.
    /// </summary>
    public static Bereich Erkennen(byte r, byte g, byte b, float hoeheAnteil)
    {
        if (b - r >= 8 && r >= 150 && hoeheAnteil > 0.33f && hoeheAnteil < 0.75f)
        {
            return Bereich.Hemd;
        }
        if (r - b >= 35 && r >= 170 && g >= 120)
        {
            return Bereich.Haut;
        }
        if (r < 110 && g < 100 && b < 100 && hoeheAnteil > 0.82f)
        {
            return Bereich.Haare;
        }
        return Bereich.Sonst;
    }

    /// <summary>Die Figur als Netz, <paramref name="hoehe"/> hoch, gefaerbt nach <paramref name="aussehen"/> (null = Voreinstellung).</summary>
    public static Netz Netz(GrafikBibliothek? grafik, PyObjekt? aussehen, float hoehe) => Netz(grafik, aussehen, hoehe, null);

    /// <summary>Hose: blaugrau unter der Huefte, Schuhe: grau ganz unten (nur wenn ein Stueck getragen wird).</summary>
    public static Bereich Kleidung(byte r, byte g, byte b, float hoeheAnteil)
    {
        if (b - r >= 30 && r < 140 && hoeheAnteil > 0.06f && hoeheAnteil < 0.36f)
        {
            return Bereich.Hose;
        }
        if (hoeheAnteil < 0.08f && Math.Abs(r - g) < 14 && Math.Abs(g - b) < 14 && r > 150)
        {
            return Bereich.Schuhe;
        }
        return Bereich.Sonst;
    }

    /// <summary>Die Figur mit getragener Kleidung (Kaufhaus): Oberteil, Hose und Schuhe umgefaerbt, Kopfbedeckung dazu.</summary>
    public static Netz Netz(GrafikBibliothek? grafik, PyObjekt? aussehen, float hoehe, IReadOnlyList<Stueck>? kleidung) =>
        Netz(grafik, aussehen, hoehe, kleidung, null, -1);

    /// <summary>Schrittbewegung Gehen (eigene Gelenk-Bewegung, in den Innenraeumen; Nico 1a, Weisung P8-14).</summary>
    public const string Gehen = "figur-gehen";

    /// <summary>Schrittbewegung Rennen (Animations/run.fbx aus dem Paket, in der Stadt; Nico 1a, Weisung P8-14).</summary>
    public const string Rennen = "figur-lauf";

    /// <summary>Phase 9 W1 (Weisung P9-3): sitzend am Schreibtisch, ein Bild (Name plus "00"), Personen auf einem Stuhl.</summary>
    public const string Sitzen = "figur-sitzen";

    /// <summary>
    /// Welle A 0.81.0 (Sammelliste 351, Weisung P12-276, Nico: „Haende auf den Beinen ablegen“): sitzend ohne Tisch (Sofa,
    /// Sessel, Bank), ein Bild (Name plus "00"); Sitzhoehe wie <see cref="Sitzen"/>, Oberschenkel waagrecht (die Figur kann
    /// bis an die Lehne rutschen), die Haende liegen auf den Knien.
    /// </summary>
    public const string SitzenFrei = "figur-sitzen-frei";

    private static readonly AsyncLocal<bool> SitzenAlt = new();

    /// <summary>Gegenprobe (nur Tests, AsyncLocal): Sitzen ohne Tisch wie bis P12-276 (Schreibtisch-Haltung, Figur an der Bank zu hoch).</summary>
    public static void SitzenAltFuerTests(bool an) => SitzenAlt.Value = an;

    /// <summary>Welle A 0.81.0 (Sammelliste 351): die Gegenprobe <see cref="SitzenAltFuerTests"/> ist an.</summary>
    public static bool SitzenWieBisher => SitzenAlt.Value;

    /// <summary>
    /// Welle A 1.3.1 (Weisung P12-348, Sammelliste 431, Nico 1a „Beine auf dem Polster“): auf Sofa, Sessel und Liegestuhl
    /// (<see cref="Innenraum.LangModelle"/>) sitzt die Figur ganz hinten an der Lehne, die Beine liegen lang auf dem Polster
    /// (gerade und zurueckgelehnt); jedes andere Sitzmoebel wie bisher <see cref="SitzBild(SitzArt)"/>.
    /// </summary>
    public static string SitzBild(SitzArt art, string? modell) => Lang(art, modell)
        ? (art == SitzArt.Zurueck ? SitzenLangZurueck : SitzenLang)
        : SitzBild(art);

    /// <summary>Welle A 1.3.1 (Sammelliste 431): sitzend mit den Beinen lang auf dem Polster (ein Bild, Name plus "00").</summary>
    public const string SitzenLang = "figur-sitzen-lang";

    /// <summary>Welle A 1.3.1 (Sammelliste 431): zurueckgelehnt mit den Beinen lang auf dem Polster (ein Bild, Name plus "00").</summary>
    public const string SitzenLangZurueck = "figur-sitzen-lang-zurueck";

    private static readonly AsyncLocal<bool> LangAlt = new();

    /// <summary>Gegenprobe (nur Tests, AsyncLocal): Sofa, Sessel und Liegestuhl wie bis A 1.3.0 (zu weit vorn, auf der Fussstuetze).</summary>
    public static void SitzenLangAltFuerTests(bool an) => LangAlt.Value = an;

    /// <summary>Welle A 1.3.1 (Sammelliste 431): auf diesem Platz sitzt die Figur mit den Beinen auf dem Polster.</summary>
    public static bool Lang(SitzArt art, string? modell) =>
        !LangAlt.Value && !SitzenAlt.Value && art is SitzArt.Sitzen or SitzArt.Zurueck && modell is not null && Innenraum.LangModelle.ContainsKey(modell);

    /// <summary>Welle A 0.81.0 (Sammelliste 351): Bewegung des Sitzbilds der Spielfigur je Platz (am PC die Schreibtisch-Haltung).</summary>
    public static string SitzBild(SitzArt art) => art switch
    {
        SitzArt.Zurueck => ZurueckAlt.Value ? SitzenZurueck : SitzenZurueck2,
        SitzArt.Sitzen when !SitzenAlt.Value => SitzenFrei,
        _ => Sitzen,
    };

    /// <summary>Welle A 0.93.0 (Weisung P12-303, Sammelliste 352): in der Luft beim Springen (ein Bild, Name plus "00"); die Hoehe rechnet das Spiel.</summary>
    public const string Springen = "figur-springen";

    /// <summary>Welle A 0.93.0 (Sammelliste 352): geduckt in der Hocke, der Kopf aufrecht ueber der Stelle wie im Stehen (ein Bild).</summary>
    public const string Ducken = "figur-ducken";

    /// <summary>Welle A 0.93.0 (Sammelliste 352): auf Haenden und Knien, der Kopf ueber der Stelle wie im Stehen, der Koerper dahinter (ein Bild).</summary>
    public const string Kriechen = "figur-kriechen";

    /// <summary>Welle A 0.93.0 (Sammelliste 352): zurueckgelehnt sitzend auf Sofa, Sessel und Liegestuhl (ein Bild, Sitzhoehe wie <see cref="SitzenFrei"/>).</summary>
    public const string SitzenZurueck = "figur-sitzen-zurueck";

    /// <summary>
    /// Welle A 0.98.0 (Weisung P12-315, Sammelliste 395: „Unterarme ragen waagerecht nach vorn“): zurueckgelehnt sitzend, die
    /// Haende ruhen auf den Oberschenkeln, die Unterarme folgen dem Koerper (neues Modell hinten angehaengt, gewaehlt ueber
    /// <see cref="SitzBild"/>; das alte <see cref="SitzenZurueck"/> bleibt fuer die Gegenprobe).
    /// </summary>
    public const string SitzenZurueck2 = "figur-sitzen-zurueck2";

    private static readonly AsyncLocal<bool> ZurueckAlt = new();

    /// <summary>Gegenprobe (nur Tests, AsyncLocal): zurueckgelehnt sitzen wie bis A 0.97.0 (Unterarme waagrecht in der Luft).</summary>
    public static void ZurueckAltFuerTests(bool an) => ZurueckAlt.Value = an;

    /// <summary>
    /// Welle A 0.93.0 (Weisung P12-303: „Wahl nur ueber eine Tabelle wie Figur.SitzBild“): Bild der Figur je Haltung im Stehen
    /// (null = stehend oder gehend wie bisher). Springen geht vor (auch im Gehen).
    /// </summary>
    public static string? HaltungBild(Koerperhaltung haltung, bool springt) => HaltungBild(haltung, springt, geht: false);

    /// <summary>
    /// Welle A 1.7.0 (Sammelliste 447, Weisung P12-367): wie <see cref="HaltungBild(Koerperhaltung, bool)"/>; kriechend liegt die
    /// Figur flach auf dem Bauch: im Gehen (<paramref name="geht"/>) die Bewegung <see cref="Robben"/> (Bild nach dem Weg,
    /// <see cref="RobbenBildNachWeg"/>), im Stand <see cref="RobbenStill"/>. Bis A 1.6.0 (Gegenprobe <see cref="KriechenAltFuerTests"/>)
    /// auf Haenden und Knien (<see cref="Kriechen"/>, ein Bild).
    /// </summary>
    public static string? HaltungBild(Koerperhaltung haltung, bool springt, bool geht) => springt ? Springen : haltung switch
    {
        Koerperhaltung.Ducken => Ducken,
        Koerperhaltung.Kriechen when KriechenAlt.Value => Kriechen,
        Koerperhaltung.Kriechen => geht ? Robben : RobbenStill,
        _ => null,
    };

    /// <summary>
    /// Welle A 1.7.0 (Sammelliste 447, Abnahmebilder Meldung P12-233): flach auf dem Bauch robben, <see cref="RobbenBilder"/> Bilder
    /// einer ganzen Bewegung (rechter Arm mit linkem Bein vor, dann umgekehrt; die greifende Hand hebt sich kurz). Der Rumpf liegt
    /// auf dem Boden (Test <c>KriechenBodenTests</c>), der Kopf ueber der Stelle wie im Stehen, der Koerper dahinter.
    /// </summary>
    public const string Robben = "figur-robben";

    /// <summary>Welle A 1.7.0: flach auf dem Bauch im Stand (ein Bild, beide Haende vorn auf dem Boden).</summary>
    public const string RobbenStill = "figur-robben-still";

    /// <summary>Welle A 1.7.0: Bilder der Bewegung <see cref="Robben"/> (eine ganze Bewegung auf den Weg eines Doppelschritts).</summary>
    public const int RobbenBilder = 8;

    /// <summary>Bild der Bewegung <see cref="Robben"/> nach dem Weg <paramref name="weg"/> bei Doppelschritt <paramref name="zyklus"/>.</summary>
    public static int RobbenBildNachWeg(double weg, double zyklus) =>
        (int)((((weg / zyklus) % 1.0) + 1.0) % 1.0 * RobbenBilder) % RobbenBilder;

    private static readonly AsyncLocal<bool> KriechenAlt = new();

    /// <summary>Gegenprobe (nur Tests, AsyncLocal): kriechen auf Haenden und Knien wie bis A 1.6.0 (ein Bild, Quader wie bisher).</summary>
    public static bool KriechenAltFuerTests { get => KriechenAlt.Value; set => KriechenAlt.Value = value; }

    /// <summary>Welle A 0.93.0: die neuen Haltungen, deren Teile am Koerper (Rock, Mantel, Kragen, Tasche) dem Koerper folgen (<see cref="Folgen"/>).</summary>
    public static readonly IReadOnlySet<string> NeueHaltungen = new HashSet<string>(StringComparer.Ordinal) { Springen, Ducken, Kriechen, SitzenZurueck, SitzenZurueck2, SitzenLang, SitzenLangZurueck, Robben, RobbenStill };

    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<GrafikModell, Dictionary<string, float>> SenkungVorrat = new();

    /// <summary>
    /// Welle A 0.93.0 (Ich-Sicht: „das Auge sinkt mit“): so weit (Anteil der Figurhoehe) liegt der Kopf im ersten Bild der
    /// Bewegung <paramref name="bewegung"/> tiefer als im Stehen (Unterkante des Kopf-Kastens, <see cref="Kopf(GrafikModell, GrafikModell)"/>;
    /// beim Robben die Mitte des Kastens); 0 ohne Grafik oder ohne Bild.
    /// </summary>
    public static float KopfSenkung(GrafikBibliothek? grafik, string? bewegung)
    {
        if (bewegung is null || grafik?.Modell(Modell) is not { } gm || grafik.Modell(BildName(bewegung, 0)) is not { } fm || fm.Dreiecke != gm.Dreiecke)
        {
            return 0f;
        }
        var vorrat = SenkungVorrat.GetValue(gm, _ => new Dictionary<string, float>(StringComparer.Ordinal));
        lock (vorrat)
        {
            if (!vorrat.TryGetValue(bewegung, out var wert))
            {
                // Welle A 1.7.0 (Sammelliste 447): beim Robben ist der Kopf nach vorn geneigt (Kinn fast am Boden, Gesicht schraeg
                // nach vorn unten); das Auge liegt dann im oberen Teil des Kopf-Kastens, ein Achtel der Kopfhoehe ueber der Mitte (im
                // Stehen ein Achtel darunter). Mit der Unterkante saesse es in Kinnhoehe dicht ueber dem Hals (IchSichtFigurTests)
                wert = Kopf(gm, gm) is { } steht && Kopf(gm, fm) is { } bild
                    ? (bewegung is Robben or RobbenStill
                        ? ((steht.Min.Y + steht.Max.Y) / 2f) - ((steht.Max.Y - steht.Min.Y) / 8f) - ((bild.Min.Y + bild.Max.Y) / 2f) - ((bild.Max.Y - bild.Min.Y) / 8f)
                        : steht.Min.Y - bild.Min.Y) / (gm.Max.Y - gm.Min.Y)
                    : 0f;
                vorrat[bewegung] = wert;
            }
            return wert;
        }
    }

    /// <summary>
    /// Welle A 0.81.0 (Sammelliste 351): so weit (Anteil der Figurhoehe) reicht der Kopf der sitzenden Figur ohne Tisch samt
    /// Haar und Kopfbedeckung hinter ihre Stelle (hinterste Ecke oberhalb von 0,68). Bestimmt, wie weit sie auf der Bank im
    /// Haeuschen bis an die Glasrueckwand rutscht (<see cref="Haltestellen.BankSitz(Haltestelle, float?)"/>).
    /// </summary>
    public static float KopfHinten(GrafikBibliothek? grafik, PyObjekt? aussehen, IReadOnlyList<Stueck>? kleidung)
    {
        var netz = Netz(grafik, aussehen, 1f, kleidung, SitzenFrei, 0);
        var ecken = netz.Ecken;
        var hinten = 0f;
        for (var i = 0; i < ecken.Count; i += Probe.Netz.Zahlen)
        {
            if (ecken[i + 1] > 0.68f)
            {
                hinten = MathF.Max(hinten, -ecken[i + 2]);
            }
        }
        return hinten;
    }

    /// <summary>
    /// Welle A 0.81.0 (Sammelliste 349), gemessen an <see cref="Sitzen"/> (Figur der Hoehe 1): Unterseite des Gesaesses ueber
    /// dem Boden der Figur.
    /// </summary>
    public const float SitzUnten = 0.282f;

    /// <summary>Welle A 0.81.0: Spalt zwischen Gesaess und Sitzflaeche (Anteil der Figurhoehe).</summary>
    public const float SitzSpalt = 0.004f;

    /// <summary>
    /// Welle A 0.81.0: so weit (Anteil der Figurhoehe) liegt die Stelle der sitzenden Figur hinter der Vorderkante des Sitzes;
    /// die Unterschenkel (hinten ab 0,055) bleiben davor frei.
    /// </summary>
    public const float SitzVor = 0.045f;

    /// <summary>Welle A 0.81.0: Ruecken der liegenden Figur unter ihrer Mitte (stehend: hinterste Stelle 0,139 hinter der Mitte).</summary>
    public const float LiegenRuecken = 0.139f;

    /// <summary>Welle A 0.81.0: so weit liegt die Figur ueber der Liegeflaeche (das Kissen ist hoeher als die Matratze).</summary>
    public const float LiegenUeber = 0.025f;

    /// <summary>Welle A 0.81.0: Kopf so weit (Anteil der Laenge) vom Kopfende, hoechstens bis die Fuesse <see cref="LiegenRand"/> vor dem Fussende liegen.</summary>
    public const float LiegenKopf = 0.12f;

    /// <summary>Welle A 0.81.0: das Kopfteil der Betten (bedSingle, bedDouble) reicht so weit (Anteil der Tiefe) nach vorn.</summary>
    public const float LiegenKopfteil = 0.1f;

    /// <summary>Welle A 0.81.0: Abstand der Fuesse vom Fussende und des Kopfs vom Kopfteil.</summary>
    public const float LiegenRand = 0.03f;

    /// <summary>Bilder je Bewegung (ein Doppelschritt), je Bild ein Modell Name plus zwei Ziffern in modelle.bin.</summary>
    public const int Bilder = 16;

    /// <summary>Modellname von Bild <paramref name="bild"/> der Bewegung <paramref name="bewegung"/>.</summary>
    public static string BildName(string bewegung, int bild) =>
        bewegung + bild.ToString("00", System.Globalization.CultureInfo.InvariantCulture);

    /// <summary>
    /// Die Figur in Bild <paramref name="bild"/> der Bewegung <paramref name="bewegung"/> (null oder -1 = stehend).
    /// Farben, Groesse und Lage kommen immer von der stehenden Figur (sonst wuerde sie je Bild pulsieren), die Ecken
    /// vom Bild der Bewegung (gleiche Dreiecke in gleicher Reihenfolge, Sammelliste 125).
    /// </summary>
    /// <remarks>
    /// A 0.68.0: sofort voll uebersetzt (ohne gestufte Uebersetzung und ohne Wechsel mitten in der Schleife, "OSR"). Mit der
    /// Kleidung am Koerper liess die beim Laufen gewechselte Fassung dieser Methode den Prozess unter Linux und macOS mit
    /// AccessViolation in <see cref="Probe.Netz.Hinzu(Teil)"/> abstuerzen (Laeufe 869/870; nachgestellt mit vielen Figuren
    /// nebenher: ohne diesen Schalter rund jeder zweite Prozess, mit DOTNET_TC_OnStackReplacement=0 keiner).
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    public static Netz Netz(GrafikBibliothek? grafik, PyObjekt? aussehen, float hoehe, IReadOnlyList<Stueck>? kleidung, string? bewegung, int bild) =>
        Bauen(grafik, aussehen, hoehe, kleidung, bewegung, bild, kopfTeile: true, out _);

    /// <summary>
    /// Wie <see cref="Netz"/>; ohne <paramref name="kopfTeile"/> fehlen Gesicht, Kopfbedeckung, Kapuze, Frisur, Bart und Brille
    /// (Weisung P12-302, Ich-Sicht). Die Dreiecke liegen fuer jedes Bild einer Bewegung in derselben Reihenfolge wie stehend.
    /// </summary>
    [MethodImpl(MethodImplOptions.AggressiveOptimization)]
    private static Netz Bauen(GrafikBibliothek? grafik, PyObjekt? aussehen, float hoehe, IReadOnlyList<Stueck>? kleidung, string? bewegung, int bild,
        bool kopfTeile, out int vorlage, float koerperBis = float.MaxValue)
    {
        vorlage = 0;
        var a = Aussehen.Normalisieren(aussehen);
        if (grafik?.Modell(Modell) is not { } gm)
        {
            return ProbeWelt.Figur();
        }
        var form = bild >= 0 && bewegung is not null && grafik.Modell(BildName(bewegung, bild)) is { } fm && fm.Dreiecke == gm.Dreiecke ? fm : gm;
        var oben = kleidung?.FirstOrDefault(k => k.Slot == "oberteil");
        var hose = kleidung?.FirstOrDefault(k => k.Slot == "hose");
        var schuhe = kleidung?.FirstOrDefault(k => k.Slot == "schuhe");
        var kopfStueck = kleidung?.FirstOrDefault(k => k.Slot == "kopf");
        // Phase 12 Welle 2 (Weisung P12-206): Kleid oder Rock, Jacke oder Mantel ueber dem Oberteil, Frisur und Bart an der 3D-Figur
        var kleid = kleidung?.FirstOrDefault(k => k.Slot == "kleid");
        var jacke = kleidung?.FirstOrDefault(k => k.Slot == "jacke");
        var frisur = Py.Str(a["frisur"]);
        var unter = Probe.Netz.Farbe(oben?.Farbe ?? Oberteil[Py.Str(a["oberteil"])]);
        var hemd = jacke is not null ? Probe.Netz.Farbe(jacke.Farbe) : kleid is { Form: "kleid" } ? Probe.Netz.Farbe(kleid.Farbe) : unter;
        var kurzarm = jacke is null && (kleid is { Form: "kleid" } || oben is { Form: "tshirt" });
        var beine = kleid is not null ? Probe.Netz.Farbe(kleid.Farbe) : (Vector3?)null;
        var kurzeBeine = kleid is not null || hose is { Form: "kurz" };
        var haut = Probe.Netz.Farbe(Haut[Py.Str(a["haut"])]);
        // A 1.62.0 (Weisung P12-877): freie Haarfarbe "#rrggbb" (Schluessel "haarton", nur C#), sonst die Farbe der Wahl
        var haar = Probe.Netz.Farbe(a["haarton"] is string frei && frei.Length == 7 && frei[0] == '#' ? frei : Haare[Py.Str(a["haarfarbe"])]);
        var groesse = gm.Max.Y - gm.Min.Y;
        var s = hoehe / groesse;
        var mitte = (gm.Min + gm.Max) / 2;
        var lage = Matrix4x4.CreateTranslation(-mitte.X, -gm.Min.Y, -mitte.Z) * Matrix4x4.CreateScale(s);
        var farben = (byte[])gm.Farben.Clone();
        // A 0.68.0 Nachbesserung (Weisung P12-209): Dreiecke, die ueber einen Saum reichen (kurze Aermel, kurze Hose, Kleid),
        // werden an der Saumhoehe geteilt; so wird der Saum eine gerade Kante statt Zacken aus Haut und Stoff.
        List<float>? zusatzEcken = null;
        List<byte>? zusatzFarben = null;
        var geteilt = new bool[gm.Dreiecke];
        // Arm-Dreiecke aus der Gehbewegung (Weisung P12-209): die Innenseite des Arms liegt naeher an der Mitte als ArmAb
        var arme = SaumAltFuerTests ? null : Arme(grafik, gm);
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            var y = (gm.Ecken[(d * 9) + 1] + gm.Ecken[(d * 9) + 4] + gm.Ecken[(d * 9) + 7]) / 3;
            byte r = farben[d * 3], g = farben[(d * 3) + 1], b = farben[(d * 3) + 2];
            var bereich = Erkennen(r, g, b, (y - gm.Min.Y) / groesse);
            if (bereich == Bereich.Sonst && (hose is not null || schuhe is not null || kleid is not null))
            {
                bereich = Kleidung(r, g, b, (y - gm.Min.Y) / groesse);
            }
            var anteil = (y - gm.Min.Y) / groesse;
            var seitlich = MathF.Abs(((gm.Ecken[d * 9] + gm.Ecken[(d * 9) + 3] + gm.Ecken[(d * 9) + 6]) / 3) - mitte.X) / groesse;
            // A 0.68.0 Nachbesserung (Weisung P12-210, Nico): Kinn, Unterkiefer und Hals vorn tragen in der Vorlage eine
            // dunklere Hautfarbe und dunkle Reste der Koteletten; umgefaerbt wirkte das wie ein Bart. Dort jetzt Haut mit der
            // Helligkeit des Gesichts.
            var vorn = (((gm.Ecken[(d * 9) + 2] + gm.Ecken[(d * 9) + 5] + gm.Ecken[(d * 9) + 8]) / 3) - mitte.Z) / groesse;
            if (!KinnAltFuerTests && Nacken(r, g, b, bereich, anteil, vorn))
            {
                // Helligkeit wie das Haar am Hinterkopf (die Vorlage ist hier heller, umgefaerbt waere das fast weiss)
                bereich = Bereich.Haare;
                r = g = b = NackenGrau;
            }
            // Welle A 1.7.0 (Weisung P12-367): die Unterseite der Fuesse traegt in der Vorlage Hautfarbe; im Stehen nie zu sehen, beim
            // Robben (und Liegen) zeigen die Sohlen nach oben. Dort jetzt eine Schuhsohle (dunkelgrau bzw. dunkler als die Schuhe)
            if (!SohleAltFuerTests && anteil < SohleBis && SohleUnten(gm, d))
            {
                var k = (schuhe is not null ? Probe.Netz.Farbe(schuhe.Farbe) * 0.55f : SohleFarbe) * 255f;
                farben[d * 3] = (byte)k.X;
                farben[(d * 3) + 1] = (byte)k.Y;
                farben[(d * 3) + 2] = (byte)k.Z;
                continue;
            }
            if (!KinnAltFuerTests && Kinn(r, g, b, bereich, anteil, seitlich, vorn))
            {
                var k = Vector3.Clamp(haut * GesichtHell, Vector3.Zero, Vector3.One) * 255f;
                farben[d * 3] = (byte)k.X;
                farben[(d * 3) + 1] = (byte)k.Y;
                farben[(d * 3) + 2] = (byte)k.Z;
                continue;
            }
            var arm = arme is not null ? arme[d] : seitlich > ArmAb;
            var (ziel, bezug) = bereich switch
            {
                // kurze Aermel (T-Shirt kurzarm, Kleid): Arm unter der Schulter in Hautfarbe
                Bereich.Hemd when kurzarm && arm && anteil < KurzarmBis => (haut, 212f),
                Bereich.Hemd => (hemd, 212f),
                Bereich.Haut => (haut, 230f),
                Bereich.Haare when kopfStueck is not null && Bedeckt(kopfStueck.Form, anteil) => (Probe.Netz.Farbe(kopfStueck.Farbe), 60f),
                Bereich.Haare when frisur == "glatze" => (haut, 60f),
                Bereich.Haare => (haar, 60f),
                // Kleid, Rock und kurze Hose: Beine unten in Hautfarbe; Kleid und Rock oben in ihrer Farbe
                Bereich.Hose when kurzeBeine && anteil < (kleid is not null ? BeinFreiKleid : BeinFreiKurz) => (haut, 115f),
                Bereich.Hose when beine is { } bf => (bf, 115f),
                Bereich.Hose when hose is not null => (Probe.Netz.Farbe(hose.Farbe), 115f),
                Bereich.Schuhe when schuhe is not null => (Probe.Netz.Farbe(schuhe.Farbe), 215f),
                _ => (Vector3.Zero, 0f),
            };
            // Saum: Hoehe (Anteil) und Farbe ueber dem Saum; unter dem Saum Haut
            (float Hoehe, Vector3 Stoff)? saum = SaumAltFuerTests ? null : bereich switch
            {
                Bereich.Hemd when kurzarm && arm => (KurzarmBis, hemd),
                Bereich.Hose when kurzeBeine => (kleid is not null ? BeinFreiKleid : BeinFreiKurz,
                    beine ?? (hose is not null ? Probe.Netz.Farbe(hose.Farbe) : haut)),
                _ => null,
            };
            if (saum is { } sm && bezug != 0)
            {
                var schnitt = gm.Min.Y + (sm.Hoehe * groesse);
                var y0 = gm.Ecken[(d * 9) + 1];
                var y1 = gm.Ecken[(d * 9) + 4];
                var y2 = gm.Ecken[(d * 9) + 7];
                var ueber = (y0 >= schnitt ? 1 : 0) + (y1 >= schnitt ? 1 : 0) + (y2 >= schnitt ? 1 : 0);
                if (ueber is 1 or 2)
                {
                    zusatzEcken ??= [];
                    zusatzFarben ??= [];
                    geteilt[d] = true;
                    var stoff = Einfaerben(sm.Stoff, r, g, b, bezug);
                    var nackt = Einfaerben(haut, r, g, b, bezug);
                    SaumTeilen(gm.Ecken, form.Ecken, d, schnitt, true, stoff, zusatzEcken, zusatzFarben);
                    SaumTeilen(gm.Ecken, form.Ecken, d, schnitt, false, nackt, zusatzEcken, zusatzFarben);
                    continue;
                }
                (ziel, bezug) = ueber == 3 ? (sm.Stoff, bezug) : (haut, bezug);
            }
            if (bezug == 0)
            {
                continue;
            }
            // Helligkeit der Vorlage behalten (Schatten), Farbe aus dem Aussehen
            var neu = Einfaerben(ziel, r, g, b, bezug);
            farben[d * 3] = neu.R;
            farben[(d * 3) + 1] = neu.G;
            farben[(d * 3) + 2] = neu.B;
        }
        var netz = new Probe.Netz();
        if (zusatzEcken is null)
        {
            netz.Hinzu(new GrafikModell(form.Name, form.Ecken, farben), lage);
        }
        else
        {
            var ecken = new List<float>(form.Ecken.Length + zusatzEcken.Count);
            var fb = new List<byte>(farben.Length + zusatzFarben!.Count);
            for (var d = 0; d < gm.Dreiecke; d++)
            {
                if (geteilt[d])
                {
                    continue;
                }
                for (var i = 0; i < 9; i++)
                {
                    ecken.Add(form.Ecken[(d * 9) + i]);
                }
                fb.Add(farben[d * 3]);
                fb.Add(farben[(d * 3) + 1]);
                fb.Add(farben[(d * 3) + 2]);
            }
            ecken.AddRange(zusatzEcken);
            fb.AddRange(zusatzFarben);
            netz.Hinzu(new GrafikModell(form.Name, [.. ecken], [.. fb]), lage);
        }
        vorlage = netz.Indizes.Count / 3;
        if (Kopf(gm, form) is { } kopf)
        {
            var teile = kopfTeile ? Gesicht(kopf.Min, kopf.Max, haut) : [];
            if (kopfTeile && kopfStueck is not null)
            {
                // Welle A 0.93.0: in den neuen Haltungen sinkt der Bommel der Muetze mit dem Kopf (bisher blieb er in Stehhoehe;
                // bisherige Bilder unveraendert)
                var bommel = NeueHaltungen.Contains(bewegung ?? "") && !FolgenAltFuerTests && Kopf(gm, gm) is { } steht
                    ? gm.Max.Y - (steht.Min.Y - kopf.Min.Y) : gm.Max.Y;
                teile.AddRange(Kopfbedeckung(kopf.Min, kopf.Max, bommel, kopfStueck));
            }
            if (kopfTeile && oben is { Form: "kapuze" } && kleid is not { Form: "kleid" })
            {
                teile.AddRange(Kapuze(kopf.Min, kopf.Max, unter));
            }
            if (kopfTeile)
            {
                teile.AddRange(Frisur(kopf.Min, kopf.Max, frisur, haar, kopfStueck));
                teile.AddRange(Bart(kopf.Min, kopf.Max, Aussehen.Wert(a, "bart"), haar));
            }
            if (kopfTeile && kleidung?.FirstOrDefault(k => k.Slot == "brille") is { } brille)
            {
                teile.AddRange(Brille(kopf.Min, kopf.Max, Probe.Netz.Farbe(brille.Farbe)));
            }
            var koerperAb = teile.Count;
            teile.AddRange(Koerper(gm, oben, kleid, jacke, kleidung?.FirstOrDefault(k => k.Slot == "tasche"), unter, hemd));
            // Welle A 0.93.0: in den neuen Haltungen folgen Rock, Mantel, Kragen und Tasche dem Koerper (bisherige Bilder unveraendert)
            var folgen = !ReferenceEquals(form, gm) && bewegung is not null && NeueHaltungen.Contains(bewegung) && !FolgenAltFuerTests;
            for (var nr = 0; nr < teile.Count; nr++)
            {
                var teil = teile[nr];
                if (folgen && nr >= koerperAb)
                {
                    var (ty1, ty2) = (teil.Y1, teil.Y2);
                    if (teil.Art == TeilArt.Quader && koerperBis < float.MaxValue)
                    {
                        var roh = gm.Min.Y + (koerperBis * hoehe / s);
                        if (MathF.Min(ty1, ty2) >= roh)
                        {
                            continue;
                        }
                        (ty1, ty2) = (MathF.Min(ty1, roh), MathF.Min(ty2, roh));
                    }
                    var abbild = Folgen(gm, form, teil with { Y1 = ty1, Y2 = ty2 });
                    netz.Kasten(teil with { Y1 = ty1, Y2 = ty2 }, p => Vector3.Transform(abbild(p), lage));
                    continue;
                }
                float y1 = (teil.Y1 - gm.Min.Y) * s, y2 = (teil.Y2 - gm.Min.Y) * s;
                if (teil.Art == TeilArt.Quader && koerperBis < float.MaxValue)
                {
                    // Weisung P12-302 (Ich-Sicht): Teile am Koerper (Kragen) enden als geschlossener Kasten am Schnitt
                    var schnitt = koerperBis * hoehe;
                    if (MathF.Min(y1, y2) >= schnitt)
                    {
                        continue;
                    }
                    (y1, y2) = (MathF.Min(y1, schnitt), MathF.Min(y2, schnitt));
                }
                netz.Hinzu(teil with
                {
                    X1 = (teil.X1 - mitte.X) * s, Y1 = y1, Z1 = (teil.Z1 - mitte.Z) * s,
                    X2 = (teil.X2 - mitte.X) * s, Y2 = y2, Z2 = (teil.Z2 - mitte.Z) * s,
                });
            }
        }
        return netz;
    }

    private static readonly AsyncLocal<bool> FolgenAlt = new();

    /// <summary>Gegenprobe (nur Tests, AsyncLocal): Teile am Koerper bleiben auch in den neuen Haltungen, wo sie im Stehen sind.</summary>
    public static bool FolgenAltFuerTests { get => FolgenAlt.Value; set => FolgenAlt.Value = value; }

    /// <summary>
    /// Welle A 0.93.0: Abbildung, mit der ein Teil am Koerper (<paramref name="teil"/>, Koordinaten der stehenden Figur) dem Bild
    /// <paramref name="form"/> folgt: die Ecken der stehenden Figur im Kasten des Teils (0,04 der Hoehe Zugabe) und dieselben Ecken im
    /// Bild bestimmen eine affine Abbildung (kleinste Quadrate). Mit weniger als 12 Ecken nur die mittlere Verschiebung.
    /// </summary>
    public static Func<Vector3, Vector3> Folgen(GrafikModell gm, GrafikModell form, Teil teil)
    {
        var zugabe = 0.04f * (gm.Max.Y - gm.Min.Y);
        Vector3 lo = new(MathF.Min(teil.X1, teil.X2) - zugabe, MathF.Min(teil.Y1, teil.Y2) - zugabe, MathF.Min(teil.Z1, teil.Z2) - zugabe);
        Vector3 hi = new(MathF.Max(teil.X1, teil.X2) + zugabe, MathF.Max(teil.Y1, teil.Y2) + zugabe, MathF.Max(teil.Z1, teil.Z2) + zugabe);
        var m = new double[4, 4];
        var r = new double[4, 3];
        var schub = Vector3.Zero;
        var zahl = 0;
        for (var i = 0; i < gm.Ecken.Length; i += 3)
        {
            var p = new Vector3(gm.Ecken[i], gm.Ecken[i + 1], gm.Ecken[i + 2]);
            if (p.X < lo.X || p.Y < lo.Y || p.Z < lo.Z || p.X > hi.X || p.Y > hi.Y || p.Z > hi.Z)
            {
                continue;
            }
            var q = new Vector3(form.Ecken[i], form.Ecken[i + 1], form.Ecken[i + 2]);
            double[] a = [p.X, p.Y, p.Z, 1];
            for (var j = 0; j < 4; j++)
            {
                for (var k = 0; k < 4; k++)
                {
                    m[j, k] += a[j] * a[k];
                }
                r[j, 0] += a[j] * q.X;
                r[j, 1] += a[j] * q.Y;
                r[j, 2] += a[j] * q.Z;
            }
            schub += q - p;
            zahl++;
        }
        if (zahl == 0)
        {
            return p => p;
        }
        var mittel = schub / zahl;
        if (zahl < 12 || Loesen(m, r) is not { } x)
        {
            return p => p + mittel;
        }
        return p => new Vector3(
            (float)((x[0, 0] * p.X) + (x[1, 0] * p.Y) + (x[2, 0] * p.Z) + x[3, 0]),
            (float)((x[0, 1] * p.X) + (x[1, 1] * p.Y) + (x[2, 1] * p.Z) + x[3, 1]),
            (float)((x[0, 2] * p.X) + (x[1, 2] * p.Y) + (x[2, 2] * p.Z) + x[3, 2]));
    }

    /// <summary>Gauss mit Pivot: m * x = r (4 x 4, drei rechte Seiten); null, wenn m (fast) singulaer ist.</summary>
    private static double[,]? Loesen(double[,] m, double[,] r)
    {
        var a = (double[,])m.Clone();
        var b = (double[,])r.Clone();
        for (var s = 0; s < 4; s++)
        {
            var piv = s;
            for (var z = s + 1; z < 4; z++)
            {
                if (Math.Abs(a[z, s]) > Math.Abs(a[piv, s]))
                {
                    piv = z;
                }
            }
            if (Math.Abs(a[piv, s]) < 1e-9)
            {
                return null;
            }
            for (var k = 0; k < 4; k++)
            {
                (a[s, k], a[piv, k]) = (a[piv, k], a[s, k]);
            }
            for (var k = 0; k < 3; k++)
            {
                (b[s, k], b[piv, k]) = (b[piv, k], b[s, k]);
            }
            for (var z = 0; z < 4; z++)
            {
                if (z == s)
                {
                    continue;
                }
                var f = a[z, s] / a[s, s];
                for (var k = 0; k < 4; k++)
                {
                    a[z, k] -= f * a[s, k];
                }
                for (var k = 0; k < 3; k++)
                {
                    b[z, k] -= f * b[s, k];
                }
            }
        }
        var x = new double[4, 3];
        for (var z = 0; z < 4; z++)
        {
            for (var k = 0; k < 3; k++)
            {
                x[z, k] = b[z, k] / a[z, z];
            }
        }
        return x;
    }

    /// <summary>
    /// Welle A 0.92.0 (Ich-Sicht, Weisung P12-301 Punkt 3): die Figur der Hoehe 1 ohne Kopf, Haar, Brille, Bart, Kapuze und
    /// Kopfbedeckung. Weisung P12-302: was zum Kopf gehoert, entscheidet die STEHENDE Figur (jedes Dreieck mit einer Ecke ueber
    /// <paramref name="bis"/> faellt weg), gezeigt wird es im Bild der Bewegung. Beim Rennen beugt sich die Figur vor, ihr Kopf
    /// sinkt bis 0,64 und rueckt nach vorn; mit einem Schnitt im Bild selbst blieben Kinn, Nacken und Haar unter dem Auge stehen
    /// (Fund Bild 04 zu P12-183). Kopfteile (Frisur, Bart, Brille, Kopfbedeckung, Kapuze) kommen gar nicht erst hinein, Teile am
    /// Koerper (Kragen) enden als geschlossener Kasten am Schnitt. Der Hals bekommt oben einen Deckel ueber seinem ganzen Rand, damit
    /// man nie in die Figur hineinsieht, und bleibt waagrecht, wo er im Stehen ist (<see cref="HalsVerschiebung"/>).
    /// </summary>
    public static Netz OhneKopf(GrafikBibliothek? grafik, PyObjekt? aussehen, IReadOnlyList<Stueck>? kleidung, string? bewegung, int bild, float bis) =>
        OhneKopfAltFuerTests ? OhneKopfAlt(grafik, aussehen, kleidung, bewegung, bild, bis) : OhneKopfMit(grafik, aussehen, kleidung, bewegung, bild, bis, out _);

    /// <summary>
    /// Weisung P12-302: um so viel (waagrecht) schiebt <see cref="OhneKopf"/> die Figur im Bild <paramref name="bild"/>, damit der Hals
    /// unter dem Auge an derselben Stelle bleibt wie im Stehen (beim Rennen beugt sich die Figur vor; ohne das laege der Hals genau
    /// unter dem Auge und fuellte den Blick nach unten). Der Kopf, in dem das Auge sitzt, bleibt so ruhig; die Beine laufen darunter.
    /// </summary>
    public static Vector3 HalsVerschiebung(GrafikBibliothek? grafik, PyObjekt? aussehen, IReadOnlyList<Stueck>? kleidung, string? bewegung, int bild, float bis)
    {
        OhneKopfMit(grafik, aussehen, kleidung, bewegung, bild, bis, out var verschiebung);
        return verschiebung;
    }

    private static Netz OhneKopfMit(GrafikBibliothek? grafik, PyObjekt? aussehen, IReadOnlyList<Stueck>? kleidung, string? bewegung, int bild, float bis,
        out Vector3 verschiebung)
    {
        var ruhe = Bauen(grafik, aussehen, 1f, kleidung, null, -1, kopfTeile: false, out var vorlage, bis);
        var gezeigt = bild >= 0 && bewegung is not null ? Bauen(grafik, aussehen, 1f, kleidung, bewegung, bild, kopfTeile: false, out _, bis) : ruhe;
        if (gezeigt.AnzahlEcken != ruhe.AnzahlEcken || gezeigt.Indizes.Count != ruhe.Indizes.Count)
        {
            // gleiche Reihenfolge fehlt (sollte nie sein): stehend zeigen statt etwas vom Kopf
            gezeigt = ruhe;
        }
        var geschnitten = gezeigt.UnterhalbIn(ruhe, bis);
        // Rand oben am Hals: Kanten nur eines Dreiecks der Vorlage (stehend knapp unter dem Schnitt, nah an der Mitte)
        var re = ruhe.Ecken;
        var ge = gezeigt.Ecken;
        var kanten = new Dictionary<(long, long), int>();
        long Punkt(uint e)
        {
            var j = (int)e * Probe.Netz.Zahlen;
            return ((long)MathF.Round(re[j] * 1e4f) * 4_000_000_000L) + ((long)MathF.Round(re[j + 1] * 1e4f) * 60_000L) + (long)MathF.Round(re[j + 2] * 1e4f);
        }
        // nur die Vorlage selbst (Teile am Koerper wie der Kragen des Mantels sind eigene, geschlossene Kaesten)
        var ix = geschnitten.Indizes;
        var bisVorlage = 0;
        while (bisVorlage + 2 < ix.Count && ix[bisVorlage] < vorlage * 3)
        {
            bisVorlage += 3;
        }
        for (var i = 0; i + 2 < bisVorlage; i += 3)
        {
            for (var k = 0; k < 3; k++)
            {
                long p1 = Punkt(ix[i + k]), p2 = Punkt(ix[i + ((k + 1) % 3)]);
                var kante = p1 < p2 ? (p1, p2) : (p2, p1);
                kanten[kante] = kanten.GetValueOrDefault(kante) + 1;
            }
        }
        Vector3 min = new(float.MaxValue), max = new(float.MinValue), rMin = new(float.MaxValue), rMax = new(float.MinValue);
        for (var i = 0; i + 2 < bisVorlage; i += 3)
        {
            for (var k = 0; k < 3; k++)
            {
                uint e1 = ix[i + k], e2 = ix[i + ((k + 1) % 3)];
                long p1 = Punkt(e1), p2 = Punkt(e2);
                if (kanten[p1 < p2 ? (p1, p2) : (p2, p1)] != 1)
                {
                    continue;
                }
                foreach (var e in (ReadOnlySpan<uint>)[e1, e2])
                {
                    var j = (int)e * Probe.Netz.Zahlen;
                    if (re[j + 1] >= bis - HalsRing && MathF.Abs(re[j]) < HalsSeitlich)
                    {
                        var p = new Vector3(ge[j], ge[j + 1], ge[j + 2]);
                        min = Vector3.Min(min, p);
                        max = Vector3.Max(max, p);
                        var r = new Vector3(re[j], re[j + 1], re[j + 2]);
                        rMin = Vector3.Min(rMin, r);
                        rMax = Vector3.Max(rMax, r);
                    }
                }
            }
        }
        if (min.X > max.X)
        {
            // ohne Rand (Probe-Figur ohne Grafik): Deckel wie stehend
            (min, max) = (new Vector3(-HalsHalb, bis, HalsVon), new Vector3(HalsHalb, bis, HalsBis));
            (rMin, rMax) = (min, max);
        }
        // der Hals bleibt waagrecht, wo er im Stehen ist (Mitte des Rands)
        verschiebung = ((rMin + rMax) / 2) - ((min + max) / 2);
        verschiebung.Y = 0f;
        var netz = new Probe.Netz();
        netz.Hinzu(geschnitten, Matrix4x4.CreateTranslation(verschiebung));
        var farbe = Vector3.Zero;
        var farbZahl = 0;
        for (var j = 0; j < re.Count; j += Probe.Netz.Zahlen)
        {
            if (re[j + 1] >= bis - 0.07f && re[j + 1] <= bis - 0.03f && MathF.Abs(re[j]) < 0.1f)
            {
                farbe += new Vector3(re[j + 6], re[j + 7], re[j + 8]);
                farbZahl++;
            }
        }
        // Deckel in der Farbe des Oberteils (wirkt von oben wie Kragen und Schultern, nicht wie Haut), ueber dem ganzen Rand
        var deckel = farbZahl > 0 ? farbe / farbZahl : Probe.Netz.Farbe(Haut[Py.Str(Aussehen.Normalisieren(aussehen)["haut"])]);
        min += verschiebung;
        max += verschiebung;
        netz.Hinzu(new Teil(TeilArt.Quader, min.X - HalsRand, MathF.Min(min.Y, max.Y - 0.04f), min.Z - HalsRand, max.X + HalsRand, max.Y, max.Z + HalsRand, deckel));
        return netz;
    }

    /// <summary>Weisung P12-302: so weit (Anteil) ragt der Deckel seitlich ueber den Rand des Halses.</summary>
    public const float HalsRand = 0.004f;

    /// <summary>Weisung P12-302: Ecken bis so weit (Anteil) unter dem Schnitt gehoeren zum Ring oben am Hals.</summary>
    public const float HalsRing = 0.03f;

    /// <summary>Weisung P12-302: der Rand am Hals liegt hoechstens so weit seitlich (Kopf und Hals; Schultern liegen weiter aussen).</summary>
    public const float HalsSeitlich = 0.1f;

    /// <summary>Weisung P12-302: Gegenprobe, die Figur ohne Kopf wie A 0.92.0 vor dem Fund (Schnitt im Bild der Bewegung).</summary>
    public static bool OhneKopfAltFuerTests
    {
        get => OhneKopfAltWert.Value;
        set => OhneKopfAltWert.Value = value;
    }

    private static readonly System.Threading.AsyncLocal<bool> OhneKopfAltWert = new();

    private static Netz OhneKopfAlt(GrafikBibliothek? grafik, PyObjekt? aussehen, IReadOnlyList<Stueck>? kleidung, string? bewegung, int bild, float bis)
    {
        var netz = Netz(grafik, aussehen, 1f, kleidung, bewegung, bild).Unterhalb(bis);
        var e = netz.Ecken;
        var summe = Vector3.Zero;
        var zahl = 0;
        for (var i = 0; i < e.Count; i += Probe.Netz.Zahlen)
        {
            if (e[i + 1] >= bis - 0.07f && e[i + 1] <= bis - 0.03f && MathF.Abs(e[i]) < 0.1f)
            {
                summe += new Vector3(e[i + 6], e[i + 7], e[i + 8]);
                zahl++;
            }
        }
        var farbe = zahl > 0 ? summe / zahl : Probe.Netz.Farbe(Haut[Py.Str(Aussehen.Normalisieren(aussehen)["haut"])]);
        netz.Hinzu(new Teil(TeilArt.Quader, -HalsHalb, bis - 0.04f, HalsVon, HalsHalb, bis, HalsBis, farbe));
        return netz;
    }

    /// <summary>Welle A 0.92.0: halbe Breite des Halsdeckels (Anteil der Hoehe).</summary>
    public const float HalsHalb = 0.04f;

    /// <summary>Welle A 0.92.0: Halsdeckel von hinten bis vorn (Anteil der Hoehe; der Hals liegt leicht vorn).</summary>
    public const float HalsVon = -0.045f;

    /// <inheritdoc cref="HalsVon"/>
    public const float HalsBis = 0.085f;

    /// <summary>Kasten der Haut am Kopf (Haut-Dreiecke oberhalb von 75 % der Hoehe), null ohne Kopf.</summary>
    public static (Vector3 Min, Vector3 Max)? Kopf(GrafikModell gm) => Kopf(gm, gm);

    /// <summary>Kopf-Kasten im Bild <paramref name="form"/>, erkannt an den Dreiecken der stehenden Figur.</summary>
    public static (Vector3 Min, Vector3 Max)? Kopf(GrafikModell gm, GrafikModell form)
    {
        var groesse = gm.Max.Y - gm.Min.Y;
        Vector3? min = null, max = null;
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            var y = (gm.Ecken[(d * 9) + 1] + gm.Ecken[(d * 9) + 4] + gm.Ecken[(d * 9) + 7]) / 3;
            if (Erkennen(gm.Farben[d * 3], gm.Farben[(d * 3) + 1], gm.Farben[(d * 3) + 2], (y - gm.Min.Y) / groesse) != Bereich.Haut
                || (y - gm.Min.Y) / groesse < 0.75f)
            {
                continue;
            }
            for (var e = 0; e < 3; e++)
            {
                var p = new Vector3(form.Ecken[(d * 9) + (e * 3)], form.Ecken[(d * 9) + (e * 3) + 1], form.Ecken[(d * 9) + (e * 3) + 2]);
                min = min is { } a ? Vector3.Min(a, p) : p;
                max = max is { } b ? Vector3.Max(b, p) : p;
            }
        }
        return min is { } mi && max is { } ma ? (mi, ma) : null;
    }

    /// <summary>
    /// Nachtrag 1 zu P7-12 (Wunsch 1, Nico): Gesicht vorn am Kopf (+z) im Massstab des Kopfs: zwei Augen
    /// (dunkel, mit hellem Glanzpunkt) und ein Mund im Hautton, dunkler und roetlicher. Die Vorlage hat ihr
    /// Gesicht nur in der Textur, die die Grafik-Bibliothek nicht mitnimmt.
    /// </summary>
    public static List<Teil> Gesicht(Vector3 min, Vector3 max, Vector3 haut)
    {
        var b = max.X - min.X;
        var h = max.Y - min.Y;
        var vorn = max.Z;
        var t = b * 0.03f;
        var mitteX = (min.X + max.X) / 2;
        var auge = Probe.Netz.Farbe("#2B2233");
        var glanz = Probe.Netz.Farbe("#F4F1FA");
        var mund = Vector3.Clamp((haut * 0.55f) + new Vector3(0.18f, 0.02f, 0.02f), Vector3.Zero, Vector3.One);
        var teile = new List<Teil>();
        var augeY = min.Y + (h * 0.55f);
        var augeB = b * 0.11f;
        var augeH = h * 0.16f;
        foreach (var seite in (float[])[-1f, 1f])
        {
            var x = mitteX + (seite * b * 0.2f);
            teile.Add(new Teil(TeilArt.Quader, x - (augeB / 2), augeY, vorn - t, x + (augeB / 2), augeY + augeH, vorn + t, auge));
            teile.Add(new Teil(TeilArt.Quader, x, augeY + (augeH * 0.6f), vorn + t, x + (augeB * 0.4f), augeY + (augeH * 0.95f), vorn + (t * 1.6f), glanz));
        }
        var mundY = min.Y + (h * 0.3f);
        teile.Add(new Teil(TeilArt.Quader, mitteX - (b * 0.14f), mundY, vorn - t, mitteX + (b * 0.14f), mundY + (h * 0.05f), vorn + t, mund));
        return teile;
    }

    /// <summary>Gruenes Ausrufezeichen ueber einer Person mit Auftrag (wie das "!" der 2D-Ansicht), Ursprung unten.</summary>
    public static Netz Ausrufezeichen(float groesse)
    {
        var gruen = Probe.Netz.Farbe("#34D399");
        var w = groesse * 0.16f;
        return Probe.Netz.Aus(
        [
            new Teil(TeilArt.Quader, -w, groesse * 0.35f, -w, w, groesse, w, gruen),
            new Teil(TeilArt.Quader, -w, 0, -w, w, groesse * 0.22f, w, gruen),
        ]);
    }
    /// <summary>
    /// Nachtrag 1 zu P7-13 (Wunsch 2): Kreis am Boden um die Spielfigur in der Stadt, in der Farbe "Kreis"
    /// des Aussehens (RING_COLORS, wie der Kreis im Buero der 2D-Ansicht). Ursprung in der Mitte, flach
    /// auf Hoehe 0; die Flaeche zeichnet ihn ohne Tiefenpruefung, damit ihn kein Haus verdeckt.
    /// </summary>
    public static Netz Ring(PyObjekt? aussehen, float radius, float breite)
    {
        var name = Aussehen.Normalisieren(aussehen)["kreis"] as string ?? "pink";
        var farbe = Probe.Netz.Farbe(KreisFarben.GetValueOrDefault(name, "#F472B6"));
        const int Stuecke = 24;
        var teile = new List<Teil>();
        for (var i = 0; i < Stuecke; i++)
        {
            // Sehnen etwas ueber die Ecke hinaus, damit zwischen den Stuecken keine Luecke bleibt
            float a = i * 2 * MathF.PI / Stuecke, b = (i + 1) * 2 * MathF.PI / Stuecke, mitte = (a + b) / 2, halb = (b - a) / 2 * 1.08f;
            teile.Add(new Teil(TeilArt.Band, radius * MathF.Sin(mitte - halb), 0f, radius * MathF.Cos(mitte - halb),
                radius * MathF.Sin(mitte + halb), breite, radius * MathF.Cos(mitte + halb), farbe));
        }
        return Probe.Netz.Aus(teile);
    }

    /// <summary>Kappe (mit Schirm nach vorn), Muetze (mit Bommel) oder Hut (mit Krempe) auf dem Kopf, Masse nach dem Kopf.</summary>
    public static List<Teil> Kopfbedeckung(Vector3 min, Vector3 max, float oben, Stueck stueck)
    {
        var f = Probe.Netz.Farbe(stueck.Farbe);
        var dunkel = f * 0.75f;
        float b = max.X - min.X, t = max.Z - min.Z, h = max.Y - min.Y, rand = b * 0.08f;
        float x1 = min.X - rand, x2 = max.X + rand, z1 = min.Z - rand, z2 = max.Z + rand;
        var teile = new List<Teil>();
        switch (stueck.Form)
        {
            case "kappe":
                // die Kappe ist das umgefaerbte Haar oben (Bedeckt), dazu der Schirm nach vorn
                teile.Add(new Teil(TeilArt.Quader, min.X + (b * 0.2f), max.Y + (h * 0.12f), max.Z - (t * 0.1f), max.X - (b * 0.2f), max.Y + (h * 0.15f), max.Z + (t * 0.12f), dunkel));
                break;
            case "muetze":
                // Umschlag am Rand und Bommel oben
                teile.AddRange(Rund(x1, z1, x2, z2, max.Y - (h * 0.06f), max.Y + (h * 0.04f), dunkel));
                teile.Add(new Teil(TeilArt.Quader, ((min.X + max.X) / 2) - (b * 0.08f), oben - (h * 0.02f), ((min.Z + max.Z) / 2) - (b * 0.08f),
                    ((min.X + max.X) / 2) + (b * 0.08f), oben + (h * 0.12f), ((min.Z + max.Z) / 2) + (b * 0.08f), Probe.Netz.Farbe("#F8FAFC")));
                break;
            case "spitzhut":
            {
                // Phase 8 W6: Hexenhut (Halloween): breite Krempe, Kegel aus vier Stufen, schraeg nach hinten, Band
                teile.AddRange(Rund(x1 - (b * 0.2f), z1 - (t * 0.2f), x2 + (b * 0.2f), z2 + (t * 0.2f), max.Y - (h * 0.02f), max.Y + (h * 0.03f), f));
                teile.AddRange(Rund(x1, z1, x2, z2, max.Y + (h * 0.03f), max.Y + (h * 0.12f), Probe.Netz.Farbe("#F97316")));
                float cx = (min.X + max.X) / 2, cz = (min.Z + max.Z) / 2;
                for (var i = 0; i < 4; i++)
                {
                    var r = b * (0.42f - (i * 0.09f));
                    var y = max.Y + (h * (0.12f + (i * 0.16f)));
                    var dz = -t * 0.06f * i;
                    teile.Add(new Teil(TeilArt.Quader, cx - r, y, cz + dz - r, cx + r, y + (h * 0.17f), cz + dz + r, f));
                }
                break;
            }
            case "zipfelmuetze":
            {
                // Phase 8 W6: Weihnachtsmuetze: weisser Rand, roter Zipfel zur Seite geneigt, weisser Bommel
                var weiss = Probe.Netz.Farbe("#F8FAFC");
                teile.AddRange(Rund(x1, z1, x2, z2, max.Y - (h * 0.08f), max.Y + (h * 0.05f), weiss));
                float cx = (min.X + max.X) / 2, cz = (min.Z + max.Z) / 2;
                for (var i = 0; i < 4; i++)
                {
                    var r = b * (0.4f - (i * 0.085f));
                    var y = max.Y + (h * (0.05f + (i * 0.09f)));
                    var dx = b * 0.16f * i;
                    teile.Add(new Teil(TeilArt.Quader, cx + dx - r, y, cz - r, cx + dx + r, y + (h * 0.12f), cz + r, f));
                }
                var bx = cx + (b * 0.68f);
                teile.Add(new Teil(TeilArt.Quader, bx - (b * 0.13f), max.Y + (h * 0.18f), cz - (b * 0.13f), bx + (b * 0.13f), max.Y + (h * 0.42f), cz + (b * 0.13f), weiss));
                break;
            }
            case "partyhut":
            {
                // Phase 8 W6: Silvester, bunter Kegel mit Streifen und Bommel
                float cx = (min.X + max.X) / 2, cz = (min.Z + max.Z) / 2;
                var streifen = Probe.Netz.Farbe("#FDE047");
                for (var i = 0; i < 5; i++)
                {
                    var r = b * (0.3f - (i * 0.055f));
                    var y = max.Y + (h * (i * 0.12f)) - (h * 0.04f);
                    teile.Add(new Teil(TeilArt.Quader, cx - r, y, cz - r, cx + r, y + (h * 0.13f), cz + r, i % 2 == 0 ? f : streifen));
                }
                teile.Add(new Teil(TeilArt.Quader, cx - (b * 0.08f), max.Y + (h * 0.6f), cz - (b * 0.08f), cx + (b * 0.08f), max.Y + (h * 0.76f), cz + (b * 0.08f), Probe.Netz.Farbe("#EC4899")));
                break;
            }
            case "hasenohren":
            {
                // Phase 8 W6: Ostern, Haarreif mit zwei langen Ohren (aussen Farbe, innen rosa)
                var rosa = Probe.Netz.Farbe("#F9A8D4");
                float cz = (min.Z + max.Z) / 2;
                teile.Add(new Teil(TeilArt.Quader, x1, max.Y - (h * 0.02f), cz - (t * 0.06f), x2, max.Y + (h * 0.04f), cz + (t * 0.06f), f * 0.85f));
                foreach (var seite in (float[])[-1f, 1f])
                {
                    var x = ((min.X + max.X) / 2) + (seite * b * 0.22f);
                    teile.Add(new Teil(TeilArt.Quader, x - (b * 0.1f), max.Y, cz - (t * 0.07f), x + (b * 0.1f), max.Y + (h * 0.75f), cz + (t * 0.07f), f));
                    teile.Add(new Teil(TeilArt.Quader, x - (b * 0.05f), max.Y + (h * 0.08f), cz + (t * 0.07f), x + (b * 0.05f), max.Y + (h * 0.68f), cz + (t * 0.09f), rosa));
                }
                break;
            }
            default:
                // Hut: Krempe rundum und Band, der Kopf des Huts ist das umgefaerbte Haar
                teile.AddRange(Rund(x1 - (b * 0.14f), z1 - (t * 0.14f), x2 + (b * 0.14f), z2 + (t * 0.14f), max.Y - (h * 0.01f), max.Y + (h * 0.03f), f));
                teile.AddRange(Rund(x1, z1, x2, z2, max.Y + (h * 0.03f), max.Y + (h * 0.09f), dunkel));
                break;
        }
        return teile;
    }

    /// <summary>Kaufhaus (Weisung P8-8c, Hinweis Chat): runde Scheibe aus vier versetzten Quadern (von oben fast rund statt eckig).</summary>
    private static List<Teil> Rund(float x1, float z1, float x2, float z2, float y1, float y2, Vector3 farbe)
    {
        float cx = (x1 + x2) / 2, cz = (z1 + z2) / 2, rx = (x2 - x1) / 2, rz = (z2 - z1) / 2;
        Teil Kasten(float fx, float fz) => new(TeilArt.Quader, cx - (rx * fx), y1, cz - (rz * fz), cx + (rx * fx), y2, cz + (rz * fz), farbe);
        return [Kasten(1f, 0.4f), Kasten(0.4f, 1f), Kasten(0.86f, 0.7f), Kasten(0.7f, 0.86f)];
    }

    /// <summary>Welche Haar-Dreiecke die Kopfbedeckung bedeckt (Hoehe relativ zur Figur).</summary>
    public static bool Bedeckt(string form, float hoeheAnteil) => form switch
    {
        "kappe" => hoeheAnteil > 0.93f,
        "muetze" => hoeheAnteil > 0.86f,
        "spitzhut" or "zipfelmuetze" => hoeheAnteil > 0.88f,
        "partyhut" or "hasenohren" => false,
        _ => hoeheAnteil > 0.89f,
    };

    /// <summary>Kapuze des Kapuzenpullis: Wulst hinten am Hals in der Farbe des Oberteils.</summary>
    public static List<Teil> Kapuze(Vector3 min, Vector3 max, Vector3 farbe)
    {
        float b = max.X - min.X, h = max.Y - min.Y;
        return
        [
            new Teil(TeilArt.Quader, min.X + (b * 0.05f), min.Y - (h * 0.25f), min.Z - (b * 0.18f), max.X - (b * 0.05f), min.Y + (h * 0.25f), min.Z + (b * 0.12f), farbe * 0.9f),
        ];
    }

    /// <summary>Gegenprobe (Weisung P12-209): Locken wie A 0.68.0 vor der Nachbesserung (nur Buckel oben).</summary>
    public static bool LockenAltFuerTests
    {
        get => LockenAlt.Value;
        set => LockenAlt.Value = value;
    }

    private static readonly System.Threading.AsyncLocal<bool> LockenAlt = new();

    /// <summary>Gegenprobe (Weisung P12-209): Saum wie A 0.68.0 vor der Nachbesserung (Farbe je ganzem Dreieck, Zacken).</summary>
    public static bool SaumAltFuerTests
    {
        get => SaumAlt.Value;
        set => SaumAlt.Value = value;
    }

    private static readonly System.Threading.AsyncLocal<bool> SaumAlt = new();

    /// <summary>Weisung P12-210: Gegenprobe, Kinn und Hals wie A 0.68.0 vor der Nachbesserung (dunkler Unterkiefer).</summary>
    internal static bool KinnAltFuerTests { get => KinnAlt.Value; set => KinnAlt.Value = value; }

    /// <summary>Welle A 1.7.0: bis zu dieser Hoehe (Anteil der Figur) zaehlt ein nach unten zeigendes Dreieck als Schuhsohle.</summary>
    public const float SohleBis = 0.02f;

    /// <summary>Welle A 1.7.0: Farbe der Schuhsohle ohne getragene Schuhe (dunkelgrau, 0..1).</summary>
    public static readonly Vector3 SohleFarbe = new(0.30f, 0.30f, 0.32f);

    /// <summary>Zeigt das Dreieck <paramref name="d"/> der stehenden Figur nach unten (Normale y unter -0,5)?</summary>
    public static bool SohleUnten(GrafikModell gm, int d)
    {
        var e = gm.Ecken;
        var a = new Vector3(e[d * 9], e[(d * 9) + 1], e[(d * 9) + 2]);
        var n = Vector3.Cross(new Vector3(e[(d * 9) + 3], e[(d * 9) + 4], e[(d * 9) + 5]) - a, new Vector3(e[(d * 9) + 6], e[(d * 9) + 7], e[(d * 9) + 8]) - a);
        return n.LengthSquared() > 0 && Vector3.Normalize(n).Y < -0.5f;
    }

    private static readonly AsyncLocal<bool> SohleAlt = new();

    /// <summary>Gegenprobe (nur Tests, AsyncLocal): Sohlen in Hautfarbe wie bis A 1.6.0.</summary>
    public static bool SohleAltFuerTests { get => SohleAlt.Value; set => SohleAlt.Value = value; }

    private static readonly System.Threading.AsyncLocal<bool> KinnAlt = new();

    /// <summary>Weisung P12-210: Kinn und Hals vorn von dieser Hoehe (Anteil) an ...</summary>
    public const float KinnAb = 0.66f;

    /// <summary>... bis unter diese Hoehe (unter den Augen; darueber Gesicht und Koteletten wie bisher).</summary>
    public const float KinnBis = 0.86f;

    /// <summary>Hoechstens so weit seitlich (Anteil der Hoehe) liegt der Kopf; Schultern und Arme liegen weiter aussen.</summary>
    public const float KinnSeitlich = 0.12f;

    /// <summary>Helligkeit der Haut an Kinn und Hals: wie das Gesicht der Vorlage (Mittel 206 zu Bezug 230, rund 0,9).</summary>
    public const float GesichtHell = 0.9f;

    /// <summary>
    /// Weisung P12-210: gehoert das Dreieck zu Kinn, Unterkiefer oder Hals vorn? Haut, Haar-Reste und hautbraune Teile
    /// (Vorlage ohne Hemd) in der Hoehe <see cref="KinnAb"/> bis <see cref="KinnBis"/>, nah an der Mitte, vor der Mitte.
    /// </summary>
    internal static bool Kinn(byte r, byte g, byte b, Bereich bereich, float anteil, float seitlich, float vorn) =>
        anteil >= KinnAb && anteil < KinnBis
        && ((bereich == Bereich.Haut && vorn > -KinnHinten)
            || (seitlich < KinnSeitlich && vorn > 0
                && (bereich == Bereich.Haare || (bereich == Bereich.Sonst && r - b >= 25 && r >= 90 && g >= 60))));

    /// <summary>
    /// Weisung P12-210: Haut am Unterkiefer auch seitlich bis knapp hinter das Ohr (Anteil der Hoehe hinter der Mitte); in der
    /// Seitenansicht war der Unterkiefer sonst grau wie ein Bartschatten.
    /// </summary>
    public const float KinnHinten = 0.08f;

    /// <summary>
    /// Weisung P12-210: dunkle Reste am Hinterkopf unter dem Haaransatz (Anteil 0,66 bis 0,82, hinter der Mitte, Mittel unter
    /// diesem Wert) sind Haar. Vorher blieben sie in der Farbe der Vorlage (dunkelbraun, bei Glatze ein schwarzer Fleck hinter
    /// dem Ohr, bei blonden Haaren ein dunkler Nacken).
    /// </summary>
    public const int NackenDunkel = 140;

    /// <summary>Weisung P12-210: Helligkeit dieser Dreiecke wie das Haar am Hinterkopf (Mittel der Vorlage dort rund 45).</summary>
    public const byte NackenGrau = 45;

    /// <summary>Weisung P12-210: gehoert das Dreieck zum Haar am Hinterkopf unter dem Haaransatz?</summary>
    internal static bool Nacken(byte r, byte g, byte b, Bereich bereich, float anteil, float vorn) =>
        bereich == Bereich.Sonst && anteil >= KinnAb && vorn < 0 && (r + g + b) / 3 < NackenDunkel;

    /// <summary>Farbe aus dem Aussehen mit der Helligkeit der Vorlage (Schatten).</summary>
    private static (byte R, byte G, byte B) Einfaerben(Vector3 ziel, byte r, byte g, byte b, float bezug)
    {
        var hell = Math.Clamp((r + g + b) / 3f / bezug, 0.55f, 1.25f);
        var neu = Vector3.Clamp(ziel * hell, Vector3.Zero, Vector3.One) * 255f;
        return ((byte)neu.X, (byte)neu.Y, (byte)neu.Z);
    }

    /// <summary>
    /// Weisung P12-209: Teil des Dreiecks <paramref name="d"/> ueber (<paramref name="oben"/>) bzw. unter der Hoehe
    /// <paramref name="schnitt"/> der stehenden Figur (<paramref name="ruhe"/>); die Teilpunkte liegen bei demselben Anteil der
    /// Kante auch im gezeigten Bild (<paramref name="bild"/>), so wandert der Saum mit dem Arm. Reihenfolge der Ecken bleibt
    /// (gleiche Vorderseite), das Vieleck (3 oder 4 Ecken) wird als Faecher in Dreiecke zerlegt.
    /// </summary>
    internal static void SaumTeilen(float[] ruhe, float[] bild, int d, float schnitt, bool oben, (byte R, byte G, byte B) farbe,
        List<float> ecken, List<byte> farben)
    {
        Span<Vector3> punkte = stackalloc Vector3[4];
        var n = 0;
        for (var i = 0; i < 3; i++)
        {
            var j = (i + 1) % 3;
            var yi = ruhe[(d * 9) + (i * 3) + 1];
            var yj = ruhe[(d * 9) + (j * 3) + 1];
            var innenI = oben ? yi >= schnitt : yi < schnitt;
            var innenJ = oben ? yj >= schnitt : yj < schnitt;
            var pi = new Vector3(bild[(d * 9) + (i * 3)], bild[(d * 9) + (i * 3) + 1], bild[(d * 9) + (i * 3) + 2]);
            var pj = new Vector3(bild[(d * 9) + (j * 3)], bild[(d * 9) + (j * 3) + 1], bild[(d * 9) + (j * 3) + 2]);
            if (innenI)
            {
                punkte[n++] = pi;
            }
            if (innenI != innenJ)
            {
                punkte[n++] = Vector3.Lerp(pi, pj, (schnitt - yi) / (yj - yi));
            }
        }
        for (var k = 1; k + 1 < n; k++)
        {
            foreach (var p in (ReadOnlySpan<Vector3>)[punkte[0], punkte[k], punkte[k + 1]])
            {
                ecken.Add(p.X);
                ecken.Add(p.Y);
                ecken.Add(p.Z);
            }
            farben.Add(farbe.R);
            farben.Add(farbe.G);
            farben.Add(farbe.B);
        }
    }

    /// <summary>Phase 12 Welle 2: Arm = seitlich weiter als dieser Anteil der Hoehe von der Mitte (Rumpf liegt innen).</summary>
    public const float ArmAb = 0.125f;

    /// <summary>
    /// Weisung P12-209: ein Dreieck gehoert zum Arm, wenn es sich in den Bildern der Gehbewegung um mehr als diesen Anteil der
    /// Hoehe nach vorn oder hinten bewegt (der Rumpf bewegt sich dort hoechstens 0,006, der Arm ab 0,035).
    /// </summary>
    public const float ArmBewegt = 0.02f;

    private static readonly ConditionalWeakTable<GrafikModell, bool[]?> ArmeVorrat = new();

    /// <summary>
    /// Weisung P12-209: Arm-Dreiecke der stehenden Figur, erkannt an der Gehbewegung (der Arm schwingt, der Rumpf nicht). Die
    /// Innenseite des Arms liegt naeher an der Mitte als <see cref="ArmAb"/>; mit der Regel nach der Lage blieb sie unter dem
    /// kurzen Aermel in Stoff (Zacken). Ohne Bilder der Gehbewegung null (dann gilt die Lage).
    /// </summary>
    public static bool[]? Arme(GrafikBibliothek grafik, GrafikModell gm) => ArmeVorrat.GetValue(gm, m =>
    {
        var bilder = Enumerable.Range(0, Bilder).Select(b => grafik.Modell(BildName(Gehen, b)))
            .Where(b => b is not null && b.Dreiecke == m.Dreiecke).ToList();
        if (bilder.Count == 0)
        {
            return null;
        }
        var groesse = m.Max.Y - m.Min.Y;
        var arme = new bool[m.Dreiecke];
        for (var d = 0; d < m.Dreiecke; d++)
        {
            var z = (m.Ecken[(d * 9) + 2] + m.Ecken[(d * 9) + 5] + m.Ecken[(d * 9) + 8]) / 3;
            float von = 0f, bis = 0f;
            foreach (var b in bilder)
            {
                var dz = ((b!.Ecken[(d * 9) + 2] + b.Ecken[(d * 9) + 5] + b.Ecken[(d * 9) + 8]) / 3) - z;
                von = MathF.Min(von, dz);
                bis = MathF.Max(bis, dz);
            }
            arme[d] = (bis - von) / groesse > ArmBewegt;
        }
        return arme;
    });

    /// <summary>Phase 12 Welle 2: kurze Aermel enden bei diesem Anteil der Hoehe (darunter Haut).</summary>
    public const float KurzarmBis = 0.53f;

    /// <summary>Phase 12 Welle 2: Beine frei unter diesem Anteil bei kurzer Hose bzw. bei Kleid und Rock.</summary>
    public const float BeinFreiKurz = 0.25f;

    /// <inheritdoc cref="BeinFreiKurz"/>
    public const float BeinFreiKleid = 0.30f;

    /// <summary>
    /// Phase 12 Welle 2 (Weisung P12-206, Nico 3a): die Frisur aus dem Aussehen auch an der 3D-Figur. „kurz“ ist das Haar der
    /// Vorlage, „glatze“ faerbt es in die Haut (im Farbdurchlauf); lang (Haar bis zur Schulter), Zopf (hinten) und Locken (Buckel
    /// oben) sind angesetzte Quader in der Haarfarbe. Locken unter einer Kopfbedeckung fallen weg (sie wuerden durchstechen).
    /// </summary>
    public static List<Teil> Frisur(Vector3 min, Vector3 max, string frisur, Vector3 haar, Stueck? kopfStueck)
    {
        float kb = max.X - min.X, kh = max.Y - min.Y, kt = max.Z - min.Z, kx = (min.X + max.X) / 2, kz = (min.Z + max.Z) / 2;
        var teile = new List<Teil>();
        switch (frisur)
        {
            case "lang":
                // hinten schmaler als der Kopf, seitlich nicht ganz bis hinten: die Figur bleibt im Halbmesser (SpielAnsprechenTests)
                teile.Add(new Teil(TeilArt.Quader, kx - (kb * 0.42f), min.Y - (kh * 0.55f), min.Z - (kt * 0.03f), kx + (kb * 0.42f), max.Y + (kh * 0.04f), kz - (kt * 0.05f), haar));
                foreach (var s in (float[])[-1f, 1f])
                {
                    teile.Add(new Teil(TeilArt.Quader, s < 0 ? min.X - (kb * 0.04f) : max.X - (kb * 0.02f), min.Y - (kh * 0.35f), min.Z + (kt * 0.1f),
                        s < 0 ? min.X + (kb * 0.02f) : max.X + (kb * 0.04f), max.Y, kz + (kt * 0.3f), haar));
                }
                break;
            case "zopf":
                teile.Add(new Teil(TeilArt.Quader, kx - (kb * 0.12f), min.Y + (kh * 0.45f), min.Z - (kt * 0.12f), kx + (kb * 0.12f), min.Y + (kh * 0.75f), min.Z + (kt * 0.02f), haar * 0.95f));
                teile.Add(new Teil(TeilArt.Quader, kx - (kb * 0.08f), min.Y - (kh * 0.45f), min.Z - (kt * 0.11f), kx + (kb * 0.08f), min.Y + (kh * 0.5f), min.Z + (kt * 0.02f), haar));
                break;
            case "locken" when kopfStueck is null || kopfStueck.Form is "partyhut" or "hasenohren":
                for (var i = 0; i < 5; i++)
                {
                    for (var j = 0; j < 3; j++)
                    {
                        var x = min.X + (kb * (0.1f + (0.2f * i)));
                        var z = min.Z + (kt * (0.15f + (0.35f * j)));
                        teile.Add(new Teil(TeilArt.Quader, x - (kb * 0.09f), max.Y - (kh * 0.02f), z - (kt * 0.1f), x + (kb * 0.09f),
                            max.Y + (kh * (0.12f + (0.04f * ((i + j) % 2)))), z + (kt * 0.1f), haar * (0.9f + (0.1f * ((i + j) % 2)))));
                    }
                }
                if (LockenAltFuerTests)
                {
                    break;
                }
                // Weisung P12-209: Locken auch an den Seiten, hinten und als Stirnlocken, damit sie von vorn und von der Seite
                // klar anders aussehen als kurzes Haar (abwechselnd hell und dunkel, versetzt in der Hoehe)
                for (var j = 0; j < 3; j++)
                {
                    var z = min.Z + (kt * (0.3f + (0.2f * j)));
                    var y = max.Y - (kh * (0.3f - (0.08f * (j % 2))));
                    foreach (var links in new[] { true, false })
                    {
                        var x1 = links ? min.X - (kb * 0.04f) : max.X - (kb * 0.06f);
                        teile.Add(new Teil(TeilArt.Quader, x1, y, z - (kt * 0.11f), x1 + (kb * 0.1f), y + (kh * 0.24f), z + (kt * 0.09f),
                            haar * (j % 2 == 0 ? 0.85f : 1.05f)));
                    }
                }
                for (var i = 0; i < 4; i++)
                {
                    var x = min.X + (kb * (0.2f + (0.2f * i)));
                    var y = max.Y - (kh * (0.42f - (0.08f * (i % 2))));
                    teile.Add(new Teil(TeilArt.Quader, x - (kb * 0.11f), y, min.Z - (kt * 0.04f), x + (kb * 0.11f), y + (kh * 0.36f), min.Z + (kt * 0.06f),
                        haar * (i % 2 == 0 ? 0.85f : 1.05f)));
                    var yv = max.Y - (kh * (0.14f + (0.04f * (i % 2))));
                    teile.Add(new Teil(TeilArt.Quader, x - (kb * 0.09f), yv, max.Z - (kt * 0.05f), x + (kb * 0.09f), max.Y + (kh * 0.02f), max.Z + (kt * 0.03f),
                        haar * (i % 2 == 0 ? 1.05f : 0.85f)));
                }
                break;
        }
        return teile;
    }

    /// <summary>Phase 12 Welle 2: Vollbart (Kinn und Wangen mit Oberlippe) oder Schnurrbart, in der Haarfarbe, vorn am Kopf.</summary>
    public static List<Teil> Bart(Vector3 min, Vector3 max, string bart, Vector3 haar)
    {
        float kb = max.X - min.X, kh = max.Y - min.Y, kt = max.Z - min.Z, kx = (min.X + max.X) / 2, kz = (min.Z + max.Z) / 2;
        var farbe = haar * 0.95f;
        var oberlippe = new Teil(TeilArt.Quader, kx - (kb * 0.2f), min.Y + (kh * 0.36f), max.Z, kx + (kb * 0.2f), min.Y + (kh * 0.42f), max.Z + (kt * 0.06f), farbe);
        return bart switch
        {
            // Wangen bis zur Vorderseite des Kopfs (unter dem Kinn sichtbar), vorn schmaler: im Halbmesser der Figur
            "vollbart" =>
            [
                new Teil(TeilArt.Quader, min.X + (kb * 0.08f), min.Y - (kh * 0.08f), kz, max.X - (kb * 0.08f), min.Y + (kh * 0.27f), max.Z - (kt * 0.01f), farbe),
                new Teil(TeilArt.Quader, kx - (kb * 0.3f), min.Y - (kh * 0.06f), kz, kx + (kb * 0.3f), min.Y + (kh * 0.25f), max.Z + (kt * 0.05f), farbe),
                oberlippe,
            ],
            "schnurrbart" => [oberlippe],
            _ => [],
        };
    }

    /// <summary>Phase 12 Welle 2: Brille, zwei Rahmen vor den Augen, Steg und Buegel bis zu den Ohren.</summary>
    public static List<Teil> Brille(Vector3 min, Vector3 max, Vector3 f)
    {
        float kb = max.X - min.X, kh = max.Y - min.Y, kt = max.Z - min.Z, kx = (min.X + max.X) / 2, kz = (min.Z + max.Z) / 2;
        var y = min.Y + (kh * 0.5f);
        var v = max.Z + (kt * 0.04f);
        var teile = new List<Teil>();
        foreach (var s in (float[])[-1f, 1f])
        {
            var x = kx + (s * kb * 0.2f);
            teile.Add(new Teil(TeilArt.Quader, x - (kb * 0.14f), y, v, x + (kb * 0.14f), y + (kh * 0.035f), v + (kt * 0.02f), f));
            teile.Add(new Teil(TeilArt.Quader, x - (kb * 0.14f), y + (kh * 0.22f), v, x + (kb * 0.14f), y + (kh * 0.255f), v + (kt * 0.02f), f));
            teile.Add(new Teil(TeilArt.Quader, x - (kb * 0.14f), y, v, x - (kb * 0.11f), y + (kh * 0.255f), v + (kt * 0.02f), f));
            teile.Add(new Teil(TeilArt.Quader, x + (kb * 0.11f), y, v, x + (kb * 0.14f), y + (kh * 0.255f), v + (kt * 0.02f), f));
            // Buegel: vom Rahmen zur Kopfseite, dann an der Seite nach hinten (im Halbmesser der Figur)
            teile.Add(new Teil(TeilArt.Quader, s < 0 ? kx - (kb * 0.36f) : kx + (kb * 0.3f), y + (kh * 0.2f), max.Z,
                s < 0 ? kx - (kb * 0.3f) : kx + (kb * 0.36f), y + (kh * 0.24f), v, f));
            teile.Add(new Teil(TeilArt.Quader, s < 0 ? kx - (kb * 0.47f) : kx + (kb * 0.3f), y + (kh * 0.2f), max.Z - (kt * 0.1f),
                s < 0 ? kx - (kb * 0.3f) : kx + (kb * 0.47f), y + (kh * 0.24f), max.Z, f));
            teile.Add(new Teil(TeilArt.Quader, s < 0 ? min.X - (kb * 0.01f) : max.X - (kb * 0.01f), y + (kh * 0.2f), kz,
                s < 0 ? min.X + (kb * 0.01f) : max.X + (kb * 0.01f), y + (kh * 0.24f), max.Z - (kt * 0.1f), f));
        }
        teile.Add(new Teil(TeilArt.Quader, kx - (kb * 0.06f), y + (kh * 0.2f), v, kx + (kb * 0.06f), y + (kh * 0.24f), v + (kt * 0.02f), f));
        return teile;
    }

    /// <summary>
    /// Phase 12 Welle 2: Teile am Koerper der stehenden Figur (Masse aus Huefte und Rumpf der Vorlage): Rock und Kleid als
    /// Glocke aus drei Stufen, Mantel bis zum Knie mit Knopfleiste und Kragen, offene Jacke mit dem Oberteil darunter als
    /// Streifen vorn und Saum, langes Hemd mit Knopfleiste und Kragen, Handtasche am Arm. Sie bewegen sich beim Gehen nicht
    /// mit (wie Hut und Kappe, Kurzplan P12-118).
    /// </summary>
    public static List<Teil> Koerper(GrafikModell gm, Stueck? oben, Stueck? kleid, Stueck? jacke, Stueck? tasche, Vector3 unter, Vector3 hemd)
    {
        var teile = new List<Teil>();
        if (oben is null && kleid is null && jacke is null && tasche is null)
        {
            return teile;
        }
        float g = gm.Max.Y - gm.Min.Y, cx = (gm.Min.X + gm.Max.X) / 2;
        float Y(float a) => gm.Min.Y + (a * g);
        Vector3 hMin = new(float.MaxValue), hMax = new(float.MinValue), rMin = new(float.MaxValue), rMax = new(float.MinValue);
        for (var d = 0; d < gm.Dreiecke; d++)
        {
            byte r = gm.Farben[d * 3], gg = gm.Farben[(d * 3) + 1], b = gm.Farben[(d * 3) + 2];
            for (var e = 0; e < 3; e++)
            {
                var p = new Vector3(gm.Ecken[(d * 9) + (e * 3)], gm.Ecken[(d * 9) + (e * 3) + 1], gm.Ecken[(d * 9) + (e * 3) + 2]);
                var a = (p.Y - gm.Min.Y) / g;
                if (Kleidung(r, gg, b, a) == Bereich.Hose && a > BeinFreiKurz)
                {
                    hMin = Vector3.Min(hMin, p);
                    hMax = Vector3.Max(hMax, p);
                }
                if (Erkennen(r, gg, b, a) == Bereich.Hemd && MathF.Abs(p.X - cx) / g < ArmAb - 0.02f)
                {
                    rMin = Vector3.Min(rMin, p);
                    rMax = Vector3.Max(rMax, p);
                }
            }
        }
        if (hMin.X > hMax.X || rMin.X > rMax.X)
        {
            return teile;
        }
        float hz = (hMin.Z + hMax.Z) / 2, hw = (hMax.X - hMin.X) / 2, ht = (hMax.Z - hMin.Z) / 2;
        void Glocke(float von, float bis, float weit, Vector3 f)
        {
            for (var i = 0; i < 3; i++)
            {
                float a1 = von - ((von - bis) * i / 3f), a2 = von - ((von - bis) * (i + 1) / 3f);
                var w = hw * (1.03f + (weit * (i + 1) / 3f));
                var t = ht * (1.08f + (weit * (i + 1) / 3f));
                teile.Add(new Teil(TeilArt.Quader, cx - w, Y(a2), hz - t, cx + w, Y(a1), hz + t, f * (1f - (0.05f * i))));
            }
        }
        switch (kleid?.Form)
        {
            case "rock":
                Glocke(0.37f, 0.22f, 0.22f, Probe.Netz.Farbe(kleid.Farbe));
                break;
            case "kleid":
                Glocke(0.37f, 0.20f, 0.28f, Probe.Netz.Farbe(kleid.Farbe));
                break;
        }
        switch (jacke?.Form)
        {
            case "mantel":
                Glocke(0.40f, 0.16f, 0.12f, hemd);
                teile.Add(new Teil(TeilArt.Quader, cx - (hw * 0.12f), Y(0.17f), rMax.Z, cx + (hw * 0.12f), Y(0.66f), rMax.Z + (g * 0.012f), hemd * 0.7f));
                teile.Add(new Teil(TeilArt.Quader, rMin.X - (g * 0.01f), Y(0.645f), rMin.Z - (g * 0.01f), rMax.X + (g * 0.01f), Y(0.68f), rMax.Z + (g * 0.01f), hemd * 0.8f));
                break;
            case "jacke":
                teile.Add(new Teil(TeilArt.Quader, cx - (hw * 0.25f), Y(0.36f), rMax.Z - (g * 0.002f), cx + (hw * 0.25f), Y(0.655f), rMax.Z + (g * 0.01f), unter));
                teile.Add(new Teil(TeilArt.Quader, rMin.X - (g * 0.008f), Y(0.355f), rMin.Z - (g * 0.008f), rMax.X + (g * 0.008f), Y(0.385f), rMax.Z + (g * 0.008f), hemd * 0.75f));
                break;
            case null when oben is { Form: "hemd_lang" } && kleid is not { Form: "kleid" }:
                teile.Add(new Teil(TeilArt.Quader, cx - (hw * 0.05f), Y(0.40f), rMax.Z, cx + (hw * 0.05f), Y(0.66f), rMax.Z + (g * 0.006f), hemd * 0.8f));
                teile.Add(new Teil(TeilArt.Quader, rMin.X + ((rMax.X - rMin.X) * 0.15f), Y(0.655f), rMin.Z + ((rMax.Z - rMin.Z) * 0.2f),
                    rMax.X - ((rMax.X - rMin.X) * 0.15f), Y(0.69f), rMax.Z + (g * 0.012f), hemd * 1.08f));
                break;
        }
        if (tasche is not null)
        {
            var f = Probe.Netz.Farbe(tasche.Farbe);
            // unter der Hand, innerhalb des Halbmessers der Figur (SpielAnsprechenTests)
            var x = cx + (g * 0.145f);
            teile.Add(new Teil(TeilArt.Quader, x - (g * 0.015f), Y(0.24f), hz - (g * 0.045f), x + (g * 0.015f), Y(0.31f), hz + (g * 0.045f), f));
            teile.Add(new Teil(TeilArt.Quader, x + (g * 0.01f), Y(0.31f), hz - (g * 0.006f), x + (g * 0.017f), Y(0.36f), hz + (g * 0.006f), f * 0.7f));
        }
        return teile;
    }
}
