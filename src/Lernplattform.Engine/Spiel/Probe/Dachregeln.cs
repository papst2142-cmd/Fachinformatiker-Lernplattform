using System.Numerics;

namespace Lernplattform.Core.Spiel.Probe;

/// <summary>
/// A 1.51.0 (Weisungen P12-609, P12-611, P12-616, P12-620): welche Flaechen eines Hauses Dach sind und welche Textur sie
/// bekommen. Die Dachart kommt aus der Quelle, nicht aus der Neigung (Fund Lokschuppen: sein flaches Satteldach galt als
/// Flachdach): eigene Satteldaecher (<see cref="TeilArt.Satteldach"/>, Feld <c>dach</c> „sattel“ oder „shed“ der Datei) und das
/// Dachmaterial der CC0-Modelle (<see cref="ModellDach"/>) sind Satteldaecher und bekommen Ziegel, auch ihre fast flachen Teile;
/// jede andere waagerechte Dachflaeche ist ein Flachdach und bekommt Bitumen. Gilt fuer alle Haeuser der Stadt und im Werkzeug
/// fuer jedes kuenftig gebaute Haus (Nico 03.12.2026, „das 3D gilt“: ein Modell mit Flachdach bleibt flach, auch wenn in der
/// Datei „sattel“ oder „shed“ steht).
/// </summary>
public static class Dachregeln
{
    /// <summary>
    /// Hoechster Abstand zu einer Dachfarbe. Eng, weil das Glas der Dachfenster der Kenney-Modelle (0,388/0,400/0,447) nur
    /// 0,009 von einem grauen Dach entfernt liegt (Fund im Entwurf P12-371: Dachfenster voller Ziegel).
    /// </summary>
    public const float Toleranz = 0.006f;

    /// <summary>Dachmaterial der CC0-Hausmodelle (Kenney, Gruen), auf allen Hoehen.</summary>
    public static readonly IReadOnlyList<Vector3> ModellDach = [new(0.3373f, 0.7373f, 0.6000f)];

    /// <summary>
    /// Weitere Dachgruen der Kenney-Hausmodelle (Veranda, Anbauten); nur wenn das ganze Dreieck ueber
    /// <see cref="ModellDachObenAb"/> liegt (darunter sind es Hecken in fast gleicher Farbe).
    /// </summary>
    public static readonly IReadOnlyList<Vector3> ModellDachOben = [new(0.3529f, 0.7686f, 0.5294f), new(0.2157f, 0.6314f, 0.4667f)];

    /// <summary>Mindesthoehe fuer <see cref="ModellDachOben"/>.</summary>
    public const float ModellDachObenAb = 0.3f;

    /// <summary>
    /// Farbe der Kanten eines Ziegeldachs (Traufbrett, Ortgang, Giebeldreieck des Dachs: Flaechen in Dachfarbe mit Normale
    /// nach oben hoechstens <see cref="KanteBis"/>), damit kein Streifen in der alten Dachfarbe unter den Ziegeln bleibt.
    /// </summary>
    public static readonly Vector3 Kante = new(0.36f, 0.17f, 0.10f);

    /// <summary>Bis zu diesem Betrag der Normale nach oben ist eine Flaeche in Dachfarbe eine Kante, darueber Dachflaeche.</summary>
    public const float KanteBis = 0.05f;

    /// <summary>Ziegel fuer alle Satteldaecher (Entwurf P12-371, Frage 1 a): Tonziegel rot (Poly Haven, CC0).</summary>
    public static int Ziegel => Texturen.Schicht("ph_clay_roof_tiles_02");

    /// <summary>Dachmaterial eines Modells? <paramref name="untenY"/> = tiefste Ecke des Dreiecks.</summary>
    public static bool IstModellDach(Vector3 farbe, float untenY) =>
        (EntwurfFarben.Value && EntwurfFarbenListe.Any(d => Vector3.Distance(d, farbe) < 0.04f))
        || ModellDach.Any(d => Vector3.Distance(d, farbe) < Toleranz)
        || (untenY > ModellDachObenAb && ModellDachOben.Any(d => Vector3.Distance(d, farbe) < Toleranz));

    /// <summary>
    /// Dachfarbe der Modelle an einer Ecke der Hoehe <paramref name="hoehe"/> (fuer die Jahreszeit: Daecher werden nie
    /// umgefaerbt, nur Schnee; Hecken in den weiteren Gruen unter <see cref="ModellDachObenAb"/> faerben sich weiter).
    /// </summary>
    public static bool IstDachfarbe(Vector3 farbe, float hoehe) =>
        ModellDach.Any(d => Vector3.Distance(d, farbe) < Toleranz)
        || (hoehe > ModellDachObenAb && ModellDachOben.Any(d => Vector3.Distance(d, farbe) < Toleranz));

    /// <summary>
    /// Kein Dach, obwohl waagerecht und oben: Vordaecher in warmen Farben (Moebelhaus mit Farbverlauf je Ecke, Markisen) und
    /// die Daecher der Bahnsteige (Hellblau). Sie behalten ihre Farbe.
    /// </summary>
    public static bool IstVordach(Vector3 f) => !VordachAus.Value && (
        (f.X > 0.85f && f.Z < 0.5f && f.Y > 0.5f && f.Y < 0.9f && f.X - f.Z > 0.45f)
        || Vector3.Distance(f, new Vector3(0.73f, 0.78f, 0.92f)) < 0.04f || Vector3.Distance(f, new Vector3(0.72f, 0.84f, 0.99f)) < 0.04f);

    /// <summary>
    /// Gegenprobe (Weisung P12-615): Dachfarben wie im ersten Entwurf P12-370 (dazu Amt-Grau und Lokschuppen-Rot als Farbe,
    /// Abstand 0,04); damals bekamen die Dachfenster des Bahnhofs Ziegel. Nur Tests, je Ablauf.
    /// </summary>
    public static bool EntwurfFarbenFuerTests { get => EntwurfFarben.Value; set => EntwurfFarben.Value = value; }
    private static readonly AsyncLocal<bool> EntwurfFarben = new();

    /// <summary>Gegenprobe: Vordaecher und Bahnsteigdaecher wie Flachdaecher behandeln (nur Tests, je Ablauf).</summary>
    public static bool VordachAusFuerTests { get => VordachAus.Value; set => VordachAus.Value = value; }
    private static readonly AsyncLocal<bool> VordachAus = new();

    private static readonly Vector3[] EntwurfFarbenListe =
        [new(0.3373f, 0.7373f, 0.6000f), new(0.3816f, 0.4035f, 0.4420f), new(0.4941f, 0.2333f, 0.1647f)];
}
