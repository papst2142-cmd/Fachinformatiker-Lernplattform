namespace Lernplattform.GodotTeil;

/// <summary>Rechteck eines Bausteins in Bildpunkten des Fensters (links, oben, Breite, Hoehe) mit Namen fuer die Fundzeile.</summary>
public readonly record struct KopfLage(string Name, float X, float Y, float B, float H)
{
    public float Rechts => X + B;

    public float Unten => Y + H;
}

/// <summary>
/// Weisung EE-W14 (Fund U1 Schriftgroesse): bei "extra gross" und "riesig" wuchs der Knopf "Zurueck zur App" bis an den oberen
/// Fensterrand und stiess auf der Startseite an das Band darunter. Die Lern-Oberflaeche prueft darum nach jedem Aufbau (Zeile
/// <c>LERNPROBE kopf &lt;seite&gt; frei</c> oder <c>LERNPROBE FEHLER kopf &lt;seite&gt;: ...</c>): (1) der Knopf haelt zu jedem
/// Fensterrand mindestens <see cref="MindestRand"/> Bildpunkte, (2) kein anderer sichtbarer Baustein liegt naeher als
/// <see cref="MindestAbstand"/> am Knopf oder unter ihm (Beruehren ist ein Fund). Reines C#, damit die Tests es pruefen.
/// </summary>
public static class KopfRand
{
    /// <summary>Kleinster Abstand des Knopfs zum Fensterrand (Stufe normal: 10 oben auf der Startseite, 5 in der Kopfleiste).</summary>
    public const float MindestRand = 4;

    /// <summary>Kleinster Abstand zu jedem anderen Baustein (Stufe normal: 8 zum Band der Startseite).</summary>
    public const float MindestAbstand = 4;

    /// <summary>Leere Liste = alles in Ordnung, sonst je Fund ein Satz.</summary>
    public static List<string> Fehler(KopfLage knopf, float fensterBreite, float fensterHoehe, IEnumerable<KopfLage> andere)
    {
        var funde = new List<string>();
        void Rand(string seite, float abstand)
        {
            if (abstand < MindestRand)
            {
                funde.Add($"{knopf.Name} {abstand:0.#} px vom Rand {seite} (mindestens {MindestRand:0})");
            }
        }
        Rand("oben", knopf.Y);
        Rand("links", knopf.X);
        Rand("rechts", fensterBreite - knopf.Rechts);
        Rand("unten", fensterHoehe - knopf.Unten);
        foreach (var a in andere)
        {
            if (a.B <= 0 || a.H <= 0)
            {
                continue;
            }
            // Abstand zweier Rechtecke: 0 bei Beruehren oder Ueberlappen
            var dx = MathF.Max(0, MathF.Max(a.X - knopf.Rechts, knopf.X - a.Rechts));
            var dy = MathF.Max(0, MathF.Max(a.Y - knopf.Unten, knopf.Y - a.Unten));
            var ueberlappt = a.X < knopf.Rechts && knopf.X < a.Rechts && a.Y < knopf.Unten && knopf.Y < a.Unten;
            var abstand = MathF.Sqrt(dx * dx + dy * dy);
            if (ueberlappt)
            {
                funde.Add($"{knopf.Name} ueberlappt {a.Name}");
            }
            else if (abstand < MindestAbstand)
            {
                funde.Add($"{knopf.Name} {abstand:0.#} px an {a.Name} (mindestens {MindestAbstand:0})");
            }
        }
        return funde;
    }
}
