namespace Lernplattform.GodotEngine;

/// <summary>
/// Weisung GU-45cj (Sammelliste 647, Nico "Jetzt beheben"): die Ende-Probe traf den Fall "Schlange beim X voll" nicht sicher (Lauf
/// 51977498957, Probe 2 <c>schlange=leer wartet_ms=49</c>). Ursache: "voll" war nur ein Augenblick. Das Skript sieht die Zeile
/// <c>SCHLANGE voll</c>, braucht bis zum X aber Zeit (Abfrage alle 50 ms, Start von fenster_x.py, Weg ueber den X-Server); bis dahin
/// hatten Godots Hilfsarbeiter die Schlange schon abgearbeitet und die Nachwirkung von <see cref="SchlangenStand.NachwirkungMs"/> war um.
/// Behebung im Probenablauf: nur mit <see cref="GodotEnde.SchlangeMessenSchalter"/> haelt das Spiel die Schlange ab dem ersten "voll"
/// selbst belegt, bis das X kommt: immer genau ein eigener Auftrag niedrigen Vorrangs, der <see cref="HalteMs"/> schlaeft; seit GU-45cq
/// stellt er vor seinem Ende selbst den naechsten an (vorher erst im naechsten Bild: bei Bildern laenger als HalteMs war die Schlange
/// dazwischen leer, Haltprobe lokal 28.12. rot). Nach dem X (GodotEnde.Beenden) kommt keiner mehr dazu; GodotEnde muss den letzten wie jeden
/// fremden Auftrag abwarten (bei der Gegenprobe ohne Leeren bleibt er stehen). Ohne den Schalter laeuft nichts davon.
/// Gegenprobe <see cref="OhneSchalter"/>: wie vorher (kein Halten), dann kann ein spaetes X den Fall wieder verfehlen.
/// </summary>
public static class SchlangeHalten
{
    /// <summary>Schlafzeit eines Halte-Auftrags: laenger als <see cref="SchlangenStand.VollAbMs"/>, damit der Mess-Auftrag dahinter
    /// sicher "voll" misst; kurz gegen die 20 s, nach denen die Probe "haengt" sagt.</summary>
    public const int HalteMs = 300;

    /// <summary>Gegenprobe: Schlange nicht halten (Stand vor GU-45cj).</summary>
    public const string OhneSchalter = "--schlange-ohne-halten";

    /// <summary>Soll jetzt ein neuer Halte-Auftrag angestellt werden?</summary>
    public static bool Anstellen(bool messen, bool ohne, bool voll, bool halteOffen, bool endeLaeuft) =>
        messen && !ohne && voll && !halteOffen && !endeLaeuft;
}
