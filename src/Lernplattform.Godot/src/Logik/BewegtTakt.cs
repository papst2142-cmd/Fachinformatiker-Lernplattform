using System.Diagnostics;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 3 Welle 3a T0 (Plan P3 Abschnitt 1, Schnittstelle fuer die Teile P3-V, P3-B, P3-Z, P3-L): fester Rechentakt fuer alles, was sich
/// in der Stadt bewegt. Godot rechnet nichts selbst: der Takt ruft dieselben Engine- und Kern-Klassen wie das Spiel der App
/// (<see cref="StadtSpiel.ZugTakt"/>, <see cref="Schranken.Weiter"/>, <see cref="Verkehr.Weiter"/>, <see cref="StadtSpiel.MitfahrtTakt"/>)
/// in derselben Reihenfolge, aber in festen Schritten von <see cref="Schritt"/> Sekunden (gleiche Lagen bei jeder Bildrate, Test
/// Gleichlauf). Die Teile lesen danach nur noch die Lagen (<see cref="Verkehr"/>, <see cref="ZugVorne"/>, <see cref="Schranken"/>,
/// <see cref="Spiel"/>) und zeichnen sie. Ohne Godot (Tests in Lernplattform.Tests). Je Bild keine neuen Objekte (Mono unter Android:
/// Speicherbereinigung = Ruckler), auch die Messung nicht.
/// </summary>
public sealed class BewegtTakt
{
    /// <summary>Ein fester Schritt (wie <see cref="Verkehr.Probe"/>: 1/60 s).</summary>
    public const double Schritt = 1.0 / 60;

    /// <summary>So viel Zeit holt ein Bild hoechstens nach (nach einem langen Bild springt nichts weit; wie die Zugszene).</summary>
    public const double HoechstensJeBild = 0.25;

    /// <summary>Feinheit der Messung "Bewegtes ms" (ms je Fach); Bilder ueber <see cref="MessBis"/> zaehlen im letzten Fach.</summary>
    public const double MessFach = 0.005;

    /// <summary>Obergrenze der Messung (ms).</summary>
    public const double MessBis = 50;

    private double _offen;
    private readonly int[] _faecher = new int[(int)(MessBis / MessFach) + 1];
    private long _msAnzahl;

    /// <summary>
    /// Takt fuer die Stadt <paramref name="szene"/> mit dem Spiel <paramref name="spiel"/> (null = nur ansehen: Autos fahren, kein Zug)
    /// und dem Verkehr <paramref name="verkehr"/> (null = <see cref="Verkehr.Fuer(StadtSzene)"/> der Szene; die Teile duerfen ihn mit
    /// <see cref="VerkehrSetzen"/> tauschen, z. B. Festgestalten).
    /// </summary>
    public BewegtTakt(StadtSzene szene, StadtSpiel? spiel, Verkehr? verkehr = null)
    {
        Szene = szene;
        Spiel = spiel;
        Verkehr = verkehr ?? Verkehr.Fuer(szene);
        if (spiel is not null)
        {
            // Nico P12-736: jede volle Spielstunde faehrt ein Zug ohne Halt (statt der Durchfahrt nach echter Zeit)
            spiel.Stundenzug = true;
        }
    }

    /// <summary>Die Stadt, deren Dinge sich bewegen.</summary>
    public StadtSzene Szene { get; }

    /// <summary>Das Spiel (Zug, Mitfahrt im Bus, Figur); null = nur ansehen.</summary>
    public StadtSpiel? Spiel { get; }

    /// <summary>Autos, Bus und Wartende (Engine).</summary>
    public Verkehr Verkehr { get; private set; }

    /// <summary>Die Schranken der Bahnuebergaenge (gehoeren zum Verkehr, null = keine beweglichen).</summary>
    public Schranken? Schranken => Verkehr.Schranken;

    /// <summary>Front des Zugs auf <see cref="StadtSzene.Zug"/> nach dem letzten Schritt; null = kein Zug zu sehen.</summary>
    public float? ZugVorne { get; private set; }

    /// <summary>Gezaehlte feste Schritte seit dem Anlegen.</summary>
    public long Schritte { get; private set; }

    /// <summary>Rechenzeit des letzten Bilds in ms (alle Schritte dieses Bilds).</summary>
    public double LetzteMs { get; private set; }

    /// <summary>Den Verkehr tauschen (z. B. Festgestalten statt Autos); die Schranken des neuen gelten ab dem naechsten Schritt.</summary>
    public void VerkehrSetzen(Verkehr verkehr) => Verkehr = verkehr;

    /// <summary>
    /// Ein Bild weiter: <paramref name="sekunden"/> seit dem letzten Bild (hoechstens <see cref="HoechstensJeBild"/>) in festen Schritten.
    /// Die Figur steht bei (<paramref name="figurX"/>, <paramref name="figurZ"/>); <paramref name="draussen"/> = nicht im Innenraum
    /// (drinnen bewegt sich draussen nichts, wie in der App). Rueckgabe: Zahl der Schritte in diesem Bild.
    /// </summary>
    public int Weiter(double sekunden, float figurX, float figurZ, bool draussen)
    {
        var start = Stopwatch.GetTimestamp();
        _offen += Math.Clamp(sekunden, 0, HoechstensJeBild);
        var n = 0;
        while (_offen >= Schritt)
        {
            _offen -= Schritt;
            Einen(figurX, figurZ, draussen);
            n++;
        }
        LetzteMs = Stopwatch.GetElapsedTime(start).TotalMilliseconds;
        _faecher[Math.Min(_faecher.Length - 1, (int)(LetzteMs / MessFach))]++;
        _msAnzahl++;
        return n;
    }

    /// <summary>Ein fester Schritt in der Reihenfolge der App: Zug, Schranken, Verkehr, Mitfahrt.</summary>
    private void Einen(float figurX, float figurZ, bool draussen)
    {
        Schritte++;
        Spiel?.ZugTakt(Schritt);
        ZugVorne = Spiel?.ZugVorne;
        if (!draussen)
        {
            return;
        }
        Schranken?.Weiter(Schritt, ZugVorne);
        // sitzt die Figur im Bus, haelt kein Auto fuer sie (wie die App)
        var imBus = Spiel?.SitztImBus == true;
        Verkehr.Weiter(Schritt, imBus ? -1000f : figurX, imBus ? -1000f : figurZ);
        Spiel?.MitfahrtTakt(Verkehr, Schritt);
    }

    /// <summary>
    /// "Bewegtes ms" seit dem Anlegen bzw. Zuruecksetzen ueber alle Bilder: Mitte und 95 % (P12-776 Frage 2 = a, je Runde in
    /// godot_bilder.log), auf <see cref="MessFach"/> genau (Obergrenze des Fachs); (0, 0) ohne Bild. Zaehlt in Faechern (keine Liste,
    /// die je Bild waechst).
    /// </summary>
    public (double Mitte, double P95) Messwerte() => (Anteil(0.5), Anteil(0.95));

    /// <summary>Bilder in dieser Runde.</summary>
    public long Gemessen => _msAnzahl;

    private double Anteil(double anteil)
    {
        if (_msAnzahl == 0)
        {
            return 0;
        }
        var ziel = (long)Math.Ceiling(_msAnzahl * anteil);
        long summe = 0;
        for (var i = 0; i < _faecher.Length; i++)
        {
            summe += _faecher[i];
            if (summe >= ziel)
            {
                return (i + 1) * MessFach;
            }
        }
        return MessBis;
    }

    /// <summary>Messung fuer die naechste Runde leeren.</summary>
    public void MessungZuruecksetzen()
    {
        Array.Clear(_faecher);
        _msAnzahl = 0;
    }

    /// <summary>
    /// Werte der Grafikstufe fuer alles Bewegte (Autos, Busse, Wartende; P12-790 B: eine Regel): die Stufe der Uebergabe der App
    /// (<paramref name="uebergabe"/>), sonst die Voreinstellung des Godot-Teils (<paramref name="godot"/> 0 Niedrig, 1 Mittel, 2 Hoch,
    /// 3 eigene = Mittel).
    /// </summary>
    /// <summary>
    /// A 1.67.0 (Weisung GU-45b Punkt 3 = a): die Einzelwerte der Uebergabe (Stufe „Eigene“ der App), sonst
    /// <see cref="StufeWerte"/>.
    /// </summary>
    public static Grafikwerte Werte(Uebergabe? uebergabe, int godot) => uebergabe?.Werte ?? StufeWerte(uebergabe?.Stufe, godot);

    /// <summary>
    /// A 1.67.0 (GU-45b Punkt 3): Kleingruen bei diesem Kameraabstand. Mit Einzelwerten der App die Regel der Einstellung
    /// (<see cref="Grafikwerte.Gruen"/>: bis „Kleingrün“-Entfernung, aus = nie), sonst wie bisher die Voreinstellung
    /// (<paramref name="vorgabe"/>).
    /// </summary>
    public static bool Gruen(Uebergabe? uebergabe, float abstand, bool vorgabe) => uebergabe?.Werte is { } w ? w.Gruen(abstand) : vorgabe;

    public static Grafikwerte StufeWerte(string? uebergabe, int godot) => (uebergabe ?? (godot is >= 0 and < 3 ? Uebergabe.Stufen[godot] : null)) switch
    {
        "niedrig" => Grafikstufen.Niedrig,
        "hoch" => Grafikstufen.Hoch,
        _ => Grafikstufen.Mittel,
    };
}
