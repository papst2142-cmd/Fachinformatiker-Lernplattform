using Godot;
using Lernplattform.GodotTeil;

namespace Lernplattform.GodotSpiel.Arkade;

/// <summary>Grafikstufe der App; „niedrig“ ist das Mindestgeraet (Lenovo).</summary>
public enum ArkadeGrafik
{
    Niedrig,
    Mittel,
    Hoch,
}

/// <summary>
/// Was die App (oder zum Testen der Wirt) einem Arkade-Spiel mitgibt. Das Spiel fragt nichts anderes von der App ab. Alles hat eine
/// Vorgabe, damit ein Spiel auch ohne App-Anbindung laeuft.
/// </summary>
public sealed class ArkadeKontext
{
    /// <summary>Kennung des Pakets, z. B. <c>arkade_neustart</c>.</summary>
    public required string Kennung { get; init; }

    /// <summary>Eigener Speicherordner des Spiels (<c>user://…/</c>), getrennt vom Lernstand; er ist beim Start da.</summary>
    public required string Speicherort { get; init; }

    /// <summary>Bedienung mit dem Finger: das Spiel zeigt seine Knoepfe auf dem Bildschirm.</summary>
    public bool Touch { get; init; }

    /// <summary>Lautstaerke der Geraeusche und der Musik, 0 bis 1 (0 = aus).</summary>
    public float Ton { get; init; } = 1;

    public float Musik { get; init; } = 1;

    /// <summary>Weisung AE-66a (Nico): jedes Arkade-Spiel startet ueberall in der niedrigen Stufe (Lenovo); hoehere Stufen nur, wenn sie jemand waehlt.</summary>
    public const ArkadeGrafik Grundstellung = ArkadeGrafik.Niedrig;

    public ArkadeGrafik Grafik { get; init; } = Grundstellung;

    /// <summary>Eigene Tasten des Spielers je Aufgabe (in der App <c>Tastenbelegung.Aktuell.Tasten</c>); null = Vorgabe der Aufgabe.</summary>
    public Func<string, IReadOnlyList<string>?>? Tasten { get; init; }

    /// <summary>
    /// Baut die Figur des Spielers mit ihrer Kleidung in Spielgroesse (Meter, Blick nach +Z, Skelett mit den UBC-Knochennamen, ohne
    /// Bewegungen); null oder Ergebnis null = das Spiel nimmt einen Platzhalter.
    /// </summary>
    public Func<Node3D?>? Figur { get; init; }

    /// <summary>Nimmt kurze Zeilen fuer das Testprotokoll entgegen (was gerade geschieht); null = kein Protokoll, so auch in der App.</summary>
    public Action<string>? Protokoll { get; init; }
}
