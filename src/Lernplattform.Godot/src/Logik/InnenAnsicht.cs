using System.Numerics;
using System.Runtime.InteropServices;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Phase 2 Teil P2-D (Weisung GP-59 Antwort 2b, Kurzplan GP-44 C1): der Innenraum, in dem die Figur ist, einfach dargestellt aus
/// den Innenraum-Daten des Kerns wie die bisherige Spielseite (<c>StadtFlaeche.BildZeichnen</c>/<c>Rechnen</c>): Boden, Moebel und
/// Modelle in einem Netz (<see cref="Innenraum.NetzOhneWaende"/>), jedes Wandstueck einzeln (vor der Kamera und zwischen Auge und
/// Figur halb durchsichtig, <see cref="Innenraum.Durchsichtig"/>), Tuerblaetter nach dem Stand der Raumtueren, Personen an ihrem
/// Platz (sitzend auf dem Stuhl mit Blick zum Tisch, sonst zur Figur), Auftrag = Ausruf ueber dem Kopf. Immer Tageslicht.
/// Ohne Godot (Tests in Lernplattform.Tests); Ecken 9 Zahlen wie <see cref="Netz.Zahlen"/> (Lage, Normale, Farbe mit Marken).
/// </summary>
public sealed class InnenAnsicht
{
    /// <summary>
    /// So tief unter der Stadt liegt der Innenraum im Godot-Teil (nur senkrecht verschoben: x und z bleiben die Werte des Kerns,
    /// Tippen und Kamera rechnen unveraendert). Die Stadt liegt dann ueber und hinter der Kamera und ist nicht im Bild.
    /// </summary>
    public const float Tiefe = -500f;

    /// <summary>
    /// Die Kapsel (Platzhalter der Figur, GP-37) drinnen in der Groesse der Figur im Innenraum (<see cref="Innenraum.FigurHoehe"/>),
    /// draussen 1: Faktor auf die Stadt-Kapsel (<see cref="Kapsel"/>).
    /// </summary>
    public static float KapselFaktor => Innenraum.FigurHoehe / Kapsel.Hoehe;

    /// <summary>
    /// Hoehe des Figurpunkts drinnen, so dass die Kapsel (Mitte bei Punkt + <see cref="Kapsel.MitteY"/>, verkleinert um
    /// <see cref="KapselFaktor"/>) auf dem Boden des Innenraums steht.
    /// </summary>
    public static float FigurY => Tiefe + (Kapsel.MitteY * (KapselFaktor - 1f));

    /// <summary>
    /// GP-60 Fund D1: Breite der Kapsel drinnen wie der Rumpf der Figur (<see cref="Figur.ArmAb"/> der Figurhoehe von der Mitte),
    /// nicht der Radius des Laufrasters der Stadt mal <see cref="KapselFaktor"/> (das war 0,52 statt 0,36 und wirkte breit und quer).
    /// Faktor auf den Radius der Stadt-Kapsel.
    /// </summary>
    public static float KapselBreiteFaktor => Figur.ArmAb * Innenraum.FigurHoehe / Kapsel.Radius;

    /// <summary>Radius einer Kapsel drinnen (Personen bekommen ein eigenes Netz in dieser Groesse).</summary>
    public static float RadiusInnen => Figur.ArmAb * Innenraum.FigurHoehe;

    private readonly Dictionary<InnenPerson, (float X, float Z, float Blick, bool Sitzt)> _personen = [];

    private InnenAnsicht(Innenraum raum) => Raum = raum;

    public Innenraum Raum { get; }

    /// <summary>Kennung der Ansicht (Raum und Etage); wechselt sie, wird neu gebaut.</summary>
    public string Ansicht => Raum.Ansicht;

    /// <summary>Ansicht des Raums, in dem die Figur ist, sonst null (draussen oder nur ansehen). Baut Netze und Laufraster vorab.</summary>
    public static InnenAnsicht? Fuer(StadtSpiel? spiel)
    {
        if (spiel?.Innen is not { } raum)
        {
            return null;
        }
        raum.Vorbereiten();
        return new InnenAnsicht(raum);
    }

    /// <summary>Ecken und Indizes eines Netzes (Kopien, fuer die Uebergabe an die Grafik).</summary>
    public static (float[] Ecken, int[] Indizes) Daten(Netz n) => (n.EckenFeld.ToArray(), MemoryMarshal.Cast<uint, int>(n.IndizesFeld).ToArray());

    /// <summary>Boden, Moebel und Modelle ohne die Wandstuecke.</summary>
    public (float[] Ecken, int[] Indizes) Grund() => Daten(Raum.NetzOhneWaende);

    /// <summary>Alle Wandstuecke mit ihrem Netz.</summary>
    public IEnumerable<(InnenWand Wand, float[] Ecken, int[] Indizes)> Waende() =>
        Raum.Waende.Select(w => { var (e, i) = Daten(Raum.WandNetzFertig(w)); return (w, e, i); });

    /// <summary>Tuerblaetter nach dem Stand der Raumtueren (offen/zu); leer = keine Raumtueren.</summary>
    public (float[] Ecken, int[] Indizes) TuerBlaetter(IReadOnlyDictionary<int, TuerOffen> offen) =>
        Raum.RaumTueren.Count == 0 ? ([], []) : Daten(Raum.TuerBlattNetz(offen));

    /// <summary>Schluessel des Tuerstands (aendert er sich, werden die Blaetter neu gebaut), wie die App.</summary>
    public static string TuerSchluessel(IReadOnlyDictionary<int, TuerOffen> offen) =>
        string.Join(",", offen.OrderBy(o => o.Key).Select(o => $"{o.Key}:{o.Value.AngelVon}:{o.Value.Seite}"));

    /// <summary>Decke und hohe Waende fuer die Ich-Sicht (wie die App; in der Ich-Sicht ist keine Wand durchsichtig).</summary>
    public (float[] Ecken, int[] Indizes) IchHuelle() => Daten(Raum.IchHuelle());

    /// <summary>
    /// Personen des Raums mit Platz und Blick (Bogenmass um die Hochachse wie <c>Matrix4x4.CreateRotationY</c> der App):
    /// auf einem Schreibtischstuhl sitzend mit dem Gesicht zum Tisch, sonst stehend und zur Figur schauend.
    /// </summary>
    public IReadOnlyDictionary<InnenPerson, (float X, float Z, float Blick, bool Sitzt)> Personen(float figurX, float figurZ)
    {
        foreach (var p in Raum.Personen)
        {
            _personen[p] = Raum.Sitz(p) is { } sitz ? (sitz.X, sitz.Z, sitz.Blick, true)
                : (p.X, p.Z, MathF.Atan2(figurX - p.X, figurZ - p.Z), false);
        }
        return _personen;
    }

    /// <summary>Wandstuecke, die halb durchsichtig werden (Auge in Koordinaten des Kerns); in der Ich-Sicht keine.</summary>
    public void Durchsichtig(Vector3 auge, float figurX, float figurZ, bool ichSicht, HashSet<InnenWand> ergebnis)
    {
        if (ichSicht)
        {
            ergebnis.Clear();
            return;
        }
        Raum.Durchsichtig(auge, figurX, figurZ, Innenraum.FigurHoehe, ergebnis);
    }
}
