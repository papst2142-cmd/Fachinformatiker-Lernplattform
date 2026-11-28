namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// Patch A 1.20.4 (Weisung P12-457 Punkt 4, Nico Antwort 2a auf P12-286): Filter fuer den linken Stick gegen das Rueckfedern beim
/// Loslassen. Beim Abheben rutscht der Daumen oft ueber den Startpunkt hinaus; dann zeigt der Stick fuer ein, zwei Bilder ein wenig
/// in die Gegenrichtung, und die Figur ging einige Millimeter zurueck (Bericht Tab A8, A 1.20.3: 12 von 18 Zeilen „zurueck“ mit Anlass
/// „Eingabe umgekehrt“, -2,2 bis -11,6 mm). Regel: zeigt der Stick gegen die zuletzt durchgelassene Richtung (Winkel ueber 90 Grad)
/// und ist der Ausschlag kleiner als <see cref="UmkehrAb"/>, steht die Figur, bis die Umkehr <see cref="HaltenSekunden"/> gehalten
/// ist; danach (und bei grossem Ausschlag sofort) gilt sie. Echtes Umkehren durch den Spieler wirkt damit sofort (grosser Ausschlag)
/// bzw. nach hoechstens 0,12 s (kleiner Ausschlag). Gehtasten filtert er nicht (die federn nicht). Nur Eingabe, kein Spielstand.
/// </summary>
public sealed class StickFilter
{
    /// <summary>Ab diesem Ausschlag (0 bis 1) wirkt eine Umkehr sofort.</summary>
    public const double UmkehrAb = 0.5;

    /// <summary>So lange muss eine kleine Umkehr gehalten werden, bis sie wirkt (Rueckfedern dauert ein bis zwei Bilder).</summary>
    public const double HaltenSekunden = 0.12;

    private (double Vor, double Seit) _letzte;
    private double _gehalten;

    /// <summary>Wie oft (Bilder) eine Rueckfeder-Eingabe ausgefiltert wurde (Bericht).</summary>
    public long Gefiltert { get; private set; }

    /// <summary>Eingabe des Sticks in diesem Bild (nach der Empfindlichkeit), <paramref name="dt"/> = Zeitschritt in Sekunden.</summary>
    public (double Vor, double Seit) Filtern((double Vor, double Seit) eingabe, double dt)
    {
        if (Alt.Value)
        {
            return eingabe;
        }
        var betrag = Math.Sqrt((eingabe.Vor * eingabe.Vor) + (eingabe.Seit * eingabe.Seit));
        if (betrag < 1e-9)
        {
            // Daumen in der Mitte: steht; die letzte Richtung bleibt fuer ein Rueckfedern danach
            _gehalten = 0;
            return eingabe;
        }
        var gegen = (eingabe.Vor * _letzte.Vor) + (eingabe.Seit * _letzte.Seit) < 0;
        if (gegen && betrag < UmkehrAb)
        {
            _gehalten += Math.Max(0, dt);
            if (_gehalten < HaltenSekunden)
            {
                Gefiltert++;
                return (0, 0);
            }
        }
        _gehalten = 0;
        _letzte = eingabe;
        return eingabe;
    }

    /// <summary>Stick losgelassen (oder kein Stick): alles vergessen.</summary>
    public void Loslassen()
    {
        _letzte = default;
        _gehalten = 0;
    }

    private static readonly AsyncLocal<bool> Alt = new();

    /// <summary>Nur Gegenprobe: ohne Filter wie bis A 1.20.3.</summary>
    public static bool AltFuerTests { get => Alt.Value; set => Alt.Value = value; }
}
