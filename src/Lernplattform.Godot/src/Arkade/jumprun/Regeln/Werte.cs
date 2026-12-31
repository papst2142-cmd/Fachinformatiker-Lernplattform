using System.Text.Json;

namespace Lernplattform.GodotSpiel.Arkade.Jumprun;

/// <summary>Zahlenwerte des Spiels aus <c>werte.json</c> des Pakets (Startwerte aus dem Konzept „Neustart“, Kapitel 2, 3 und 6).</summary>
public sealed record Werte
{
    public required float LaufTempo { get; init; }
    public required float Beschleunigung { get; init; }
    public required float BeschleunigungLuft { get; init; }

    /// <summary>Hoehe und Weite des einfachen Sprungs bei vollem Lauf; daraus folgen Schwerkraft und Absprung.</summary>
    public required float SprungHoehe { get; init; }
    public required float SprungWeite { get; init; }

    /// <summary>Hoehe des Doppelsprungs, wenn der zweite Sprung am hoechsten Punkt kommt.</summary>
    public required float DoppelHoehe { get; init; }

    /// <summary>Losgelassene Taste: der Rest des Aufstiegs wird auf diesen Anteil gekuerzt.</summary>
    public required float KurzAnteil { get; init; }

    /// <summary>So lange zaehlt ein Sprung nach der Kante noch (s).</summary>
    public required float KantenZeit { get; init; }

    /// <summary>So lange wird ein zu frueher Druck bei der Landung nachgeholt (s).</summary>
    public required float MerkZeit { get; init; }

    public required int Herzen { get; init; }
    public required int HerzenRuhig { get; init; }
    public required float Unverwundbar { get; init; }
    public required int ZellenJeHerz { get; init; }

    public required float SchussTempo { get; init; }
    public required float SchussRadius { get; init; }
    public required float Ankuendigung { get; init; }
    public required float Pause { get; init; }
    public required float PauseRuhig { get; init; }

    /// <summary>Abstand der Schuesse einer Salve (s); so kurz, dass ein Sprung ueber alle reicht.</summary>
    public required float SalvenAbstand { get; init; }

    /// <summary>So weit (waagerecht) sieht ein Gegner; kleiner als die halbe Bildbreite, damit nie von ausserhalb geschossen wird.</summary>
    public required float Sicht { get; init; }

    public required int KrabblerLeben { get; init; }
    public required float KrabblerTempo { get; init; }
    /// <summary>So nah bemerkt ein Krabbler die Figur: er stutzt (s) und kommt dann mit diesem Tempo auf sie zu; 0 = er laeuft nur hin und her.</summary>
    public required float AufmerkWeite { get; init; }
    public required float AufmerkZeit { get; init; }
    public required float AufmerkTempo { get; init; }

    /// <summary>Riesenkrabbler: so oft muss man auf seinen Schalter springen; Tempo des Anlaufs, je Treffer um so viel schneller.</summary>
    public required int RieseLeben { get; init; }
    public required float RieseAnlauf { get; init; }
    public required float RieseSchneller { get; init; }

    /// <summary>Riesenkrabbler (s): scharren vor dem Anlauf, danach in der Wand feststecken.</summary>
    public required float RieseScharrt { get; init; }
    public required float RieseSteckt { get; init; }

    /// <summary>Riesenauge: Tempo des Strahls (je Treffer so viel schneller), halbe Breite und Hoehe der Glut am Boden.</summary>
    public required float StrahlTempo { get; init; }
    public required float StrahlSchneller { get; init; }
    public required float StrahlHalb { get; init; }
    public required float StrahlHoehe { get; init; }

    /// <summary>Riesenauge: so viele Strahlen der Schrotflinte haelt die Klappe aus; so lange (s) liegt es ueberhitzt am Boden, so lange bleibt die Klappe offen.</summary>
    public required int KlappeLeben { get; init; }
    public required float AugeHeiss { get; init; }
    public required float AugeOffen { get; init; }

    /// <summary>Wachkoloss: so viele Schuesse des Maschinengewehrs halten seine Beine aus; so lange (s) kniet er dann; Tempo beim Gehen und das seiner Stoßwellen.</summary>
    public required int KolossBeine { get; init; }
    public required float KolossKniet { get; init; }
    public required float KolossTempo { get; init; }
    public required float WellenTempo { get; init; }

    /// <summary>NULL (s): der Schatten des Greifarms wandert nicht mehr, dann schlaegt er zu und steckt so lange fest.</summary>
    public required float ArmZielt { get; init; }
    public required float ArmSteckt { get; init; }

    public required int AugeLeben { get; init; }
    public required float AugeTempo { get; init; }

    public required int PingLadungen { get; init; }
    public required int PingLadungenRuhig { get; init; }
    public required float PingLaden { get; init; }

    /// <summary>Hoehe der Figur beim Rutschen; Dauer (s) und Tempo eines Rutschers, danach eine kurze Pause.</summary>
    public required float RutschHoehe { get; init; }
    public required float RutschZeit { get; init; }
    public required float RutschTempo { get; init; }
    public required float RutschPause { get; init; }

    /// <summary>Stampfen: erst kurz in der Luft stehen (s), dann mit diesem Tempo nach unten, danach kurz am Boden haften (s).</summary>
    public required float StampfAnlauf { get; init; }
    public required float StampfTempo { get; init; }
    public required float StampfHaften { get; init; }

    /// <summary>So weit reicht die Explosion einer Mine, auch zur Figur; so lange brauchen Nachbarminen, bis sie mitgehen (s).</summary>
    public required float MinenRadius { get; init; }
    public required float MinenKette { get; init; }
    public required int SicherungLeben { get; init; }

    /// <summary>So viele Strahlen der Schrotflinte haelt eine morsche Wand aus.</summary>
    public required int WandLeben { get; init; }

    public required IReadOnlyList<Waffe> Waffen { get; init; }

    /// <summary>Laeufer (ARK-42): Treffer, Tempo, Sprunghoehe (m) und Pause zwischen zwei Schuessen (s): er schiesst langsam.</summary>
    public required int LaeuferLeben { get; init; }
    public required float LaeuferTempo { get; init; }
    public required float LaeuferSprung { get; init; }
    public required float LaeuferPause { get; init; }

    /// <summary>Schilddrohne (ARK-42): Treffer von hinten, Tempo hinter ihrem Schuetzling her, und so lange (s) dauert es, bis sie sich umdreht.</summary>
    public required int SchildLeben { get; init; }
    public required float SchildTempo { get; init; }
    public required float SchildWende { get; init; }

    /// <summary>Suchdrohne (ARK-40/42): Treffer, Tempo; der Kegel wird je Meter unter der Lampe so viel breiter (zu jeder Seite).</summary>
    public required int SpaeherLeben { get; init; }
    public required float SpaeherTempo { get; init; }
    public required float KegelBreite { get; init; }

    /// <summary>Sieht die Suchdrohne die Figur, laufen gehende Gegner so nah (m) so lange (s) auf sie zu.</summary>
    public required float AlarmWeite { get; init; }
    public required float AlarmZeit { get; init; }

    /// <summary>Haftlaeufer (ARK-89): Treffer, Tempo, und so lange (s) braucht er um die Kante seiner Platte.</summary>
    public required int HaftLeben { get; init; }
    public required float HaftTempo { get; init; }
    public required float HaftWende { get; init; }

    /// <summary>Greifer (ARK-89): so viele Treffer haelt sein Auge je Runde aus; so lange (s) stecken seine Finger im Boden; Tempo, mit dem er ueber der Figur mitwandert.</summary>
    public required int GreiferAuge { get; init; }
    public required float GreiferSteckt { get; init; }
    public required float GreiferTempo { get; init; }

    public float Schwerkraft => 8 * SprungHoehe * LaufTempo * LaufTempo / (SprungWeite * SprungWeite);
    public float Absprung => MathF.Sqrt(2 * Schwerkraft * SprungHoehe);
    public float Zweiter => MathF.Sqrt(2 * Schwerkraft * (DoppelHoehe - SprungHoehe));

    public static Werte Lesen(string json) => JsonSerializer.Deserialize<Werte>(json, Json.Art) ?? throw new FormatException("werte.json ist leer");
}

/// <param name="JeSekunde">Schuesse (Salven) je Sekunde.</param>
/// <param name="Winkel">Je Strahl der Winkel in Grad zur Zielrichtung.</param>
/// <param name="Griff">So weit vor der Koerpermitte haelt die Hand den Griff (m).</param>
/// <param name="Groesse">Vergroesserung des Modells.</param>
/// <param name="Lauf">Vorderes Ende des Laufs im Modell, vom Griff aus: nach vorn, nach oben (die Tests vergleichen es mit dem Modell).</param>
/// <param name="Stuetze">Hier fasst die linke Hand an, vom Griff aus; null = beide Haende am Griff.</param>
/// <param name="Kolben">So weit (m) liegt der Kolben (Mitte bis Unterkante) unter dem Lauf; 0, wenn beide auf einer Linie liegen.</param>
/// <param name="Bricht">Bricht morsche Waende auf.</param>
/// <param name="Bremst">Schießt schnell genug, um die Beine des Wachkolosses lahmzulegen.</param>
public sealed record Waffe(string Name, string Modell, float JeSekunde, int Schaden, float Tempo, float Weite, IReadOnlyList<float> Winkel,
    float Griff, float Groesse, float[] Lauf, float[]? Stuetze = null, bool Bricht = false, bool Bremst = false, float Kolben = 0)
{
    /// <summary>Von der Koerpermitte bis zur Muendung.</summary>
    public float Muendung => Griff + (Lauf[0] * Groesse);
}

internal static class Json
{
    public static readonly JsonSerializerOptions Art = new() { PropertyNameCaseInsensitive = true, ReadCommentHandling = JsonCommentHandling.Skip };
}
