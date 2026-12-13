using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// A 1.62.0 (Weisung P12-861 Schritt E2, Nicos Antworten zu B2P-31): Tempo der 3D-Spielfigur im Godot-Spiel.
/// <list type="bullet">
/// <item>F1 = a: Hoechsttempo 3,0 m/s (Joggen langsamer abgespielt); F2 = a: Gehen und Joggen stufenlos gemischt, Fuss-Halt nur
/// solange der Fuss steht; F3 = b: die Spieluhr zaehlt den Weg, ein Spieltag dauert
/// bei 3,0 m/s 24 Minuten (Weisung P12-876: Stadt 1 Fassung 8, Uhr 65 je 144, Test GodotP3GehzeitTests); F4 = b: PC Pfeile/WASD = Gehen, mit Umschalttaste
/// Joggen. Joystick stufenlos von 0 bis Hoechsttempo (P12-860 F2).</item>
/// <item>Der Kern fuehrt die Figur mit <see cref="StadtSpiel.Tempo"/> mal <see cref="StadtSpiel.TempoFaktor"/>; hier steht der
/// Faktor. Drinnen ist 1 m = <see cref="Innenraum.Meter"/> Einheiten, draussen <see cref="StadtSzene.Meter"/>. Drinnen geht die
/// Figur hoechstens so schnell wie bisher (Faktor hoechstens 1, 2,1 m/s; Befund B2P-32a).</item>
/// </list>
/// Reine Logik ohne Godot (Tests in Lernplattform.Tests).
/// </summary>
public static class FigurGang
{
    /// <summary>Hoechsttempo der Figur in m/s (B2P-31 F1 = a).</summary>
    public const float HoechstMs = 3.0f;

    /// <summary>So schnell aendert die Figur ihr Tempo (m/s je Sekunde): von Gehen auf Joggen in rund einer halben Sekunde.</summary>
    public const float Beschleunigung = 4f;

    /// <summary>So schnell bremst die Figur beim Loslassen (m/s je Sekunde): aus dem Joggen in rund einer halben Sekunde.</summary>
    public const float Bremsen = 6f;

    /// <summary>Tempo beim Anlaufen und am Ende des Auslaufs (m/s).</summary>
    public const float Anlauf = 0.3f;

    /// <summary>So lange laeuft die Figur nach dem Loslassen hoechstens aus (s), dann steht sie.</summary>
    public const float AuslaufHoechstens = 1.2f;

    /// <summary>Unter diesem Anteil der Eingabe (Stick, Tasten) steht die Figur.</summary>
    public const float Totzone = 0.1f;

    /// <summary>Einheiten der Welt je Meter (drinnen der Massstab der Innenraeume).</summary>
    public static float EinheitenJeMeter(bool innen) => innen ? Innenraum.Meter : StadtSzene.Meter;

    /// <summary>Tempo des Kerns ohne Faktor in m/s (draussen 17,5, drinnen 2,1).</summary>
    public static float KernMs(bool innen) => StadtSpiel.Tempo / EinheitenJeMeter(innen);

    /// <summary>
    /// Wunschtempo in m/s: Tasten (Laenge <paramref name="tasten"/> 0 oder 1) gehen im Gehtempo <paramref name="gehMs"/>, mit
    /// Umschalttaste im Hoechsttempo; der Stick (Laenge 0..1) stufenlos bis zum Hoechsttempo. Tasten und Stick zugleich: das groessere.
    /// </summary>
    public static float Wunsch(float tasten, float stick, bool umschalt, float gehMs)
    {
        var t = tasten >= Totzone ? (umschalt ? HoechstMs : gehMs) : 0f;
        var s = stick >= Totzone ? Math.Clamp(stick, 0f, 1f) * HoechstMs : 0f;
        return Math.Max(t, s);
    }

    /// <summary>Tempo zum naechsten Bild: hoechstens <see cref="Beschleunigung"/> mal <paramref name="dt"/> naeher an den Wunsch.</summary>
    public static float Naeher(float jetzt, float wunsch, float dt)
    {
        var schritt = Beschleunigung * Math.Max(0f, dt);
        return wunsch > jetzt ? Math.Min(wunsch, jetzt + schritt) : Math.Max(wunsch, jetzt - schritt);
    }

    /// <summary>Faktor auf das Tempo des Kerns fuer <paramref name="ms"/> m/s (drinnen hoechstens 1).</summary>
    public static double Faktor(float ms, bool innen)
    {
        var f = ms / KernMs(innen);
        return innen ? Math.Min(1f, f) : f;
    }

    /// <summary>Faktor fuer angetippte Wege: Joggen im Hoechsttempo (sonst ginge die Figur mit 1 m/s quer durch die Stadt).</summary>
    public static double WegFaktor(bool innen) => Faktor(HoechstMs, innen);

    /// <summary>
    /// Anteil Joggen im Hoechsttempo (Weisung P12-885, Nico B2P-34a F1 = b: „ruhiger Laufschritt“): bei 3,0 m/s 60 % Joggen und
    /// 40 % Gehen gemischt; das Tempo bleibt 3,0 m/s (die Schrittlaenge der Mischung bestimmt die Schrittfolge).
    /// </summary>
    public const float JoggenImHoechsttempo = 0.6f;

    /// <summary>
    /// Mischung Gehen (0) bis Joggen (1) zum Tempo <paramref name="ms"/>: bis zum Gehtempo Gehen, darueber stufenlos bis
    /// <see cref="JoggenImHoechsttempo"/> im Hoechsttempo (und darueber).
    /// </summary>
    public static float Mischung(float ms, float gehMs) => Math.Clamp((ms - gehMs) / (HoechstMs - gehMs), 0f, 1f) * JoggenImHoechsttempo;
}

/// <summary>
/// A 1.62.0 (Weisung P12-861, B2P-30 Abschnitt 2, F4 = a): welche Figurteile zu einem Aussehen gehoeren. Koerper "offen"
/// (alter Spielstand vor der Frage) zeigt den Mann. Reine Logik ohne Godot.
/// </summary>
public static class FigurWahl
{
    public static string Koerper(PyObjekt? aussehen) => Aussehen.Wert(Aussehen.Normalisieren(aussehen), "koerper") == "frau" ? "frau" : "mann";

    public static string Kleidung(PyObjekt? aussehen) => Aussehen.Wert(Aussehen.Normalisieren(aussehen), "kleidung");

    public static string? Frisur(PyObjekt? aussehen) => FigurTabelle.FrisurZu(Aussehen.Wert(Aussehen.Normalisieren(aussehen), "frisur"));

    public static bool Bart(PyObjekt? aussehen) => FigurTabelle.MitBart(Aussehen.Wert(Aussehen.Normalisieren(aussehen), "bart"));

    /// <summary>Muss der Spielstand noch "Mann oder Frau?" beantworten (B2P-30 F1 = a)?</summary>
    public static bool KoerperOffen(PyObjekt? aussehen) => Aussehen.Wert(Aussehen.Normalisieren(aussehen), "koerper") == "offen";

    /// <summary>Schluessel der Teile (gleicher Schluessel = gleiche Figur, kein Neubau).</summary>
    public static string Schluessel(PyObjekt? aussehen)
    {
        var (o, h, r) = FigurAnlageFarben.Kapsel(aussehen);
        return string.Join('|', Koerper(aussehen), Kleidung(aussehen), Frisur(aussehen) ?? "-", Bart(aussehen) ? "bart" : "-", o, h, r);
    }
}
