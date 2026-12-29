using Godot;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.GodotSpiel;
using Lernplattform.GodotTeil;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Eine Engine U5 (EE-W31/GU-45cl, Uebergabe GU Teil 69): der Spiel-Teil der einen App, wie er in der App an
/// <c>Programmende.VorDemAbgleich</c>, <c>SpielStart.EntfernenSperre</c> und <c>MainView.Zeige("game")</c> haengt.
/// <list type="bullet">
/// <item><see cref="VorDemEnde"/>: frei Gegangenes als Halt und alle offenen Spielschritte schreiben, bevor der Lernstand zugeht
/// (<see cref="LernProgramm"/> ruft es vor <see cref="Zustand.Beenden"/>; beide Aufrufe gelten fuer alle Spiele und Schlangen des
/// Prozesses, auch die der Stadt im selben Prozess).</item>
/// <item><see cref="Sperre"/>: Entfernen eines Pakets gesperrt, solange die Figur des aktiven Spielstands in seiner Stadt ist
/// (fuer <see cref="PaketDienst.SpielSperre"/>), gleiche Rechnung wie die App.</item>
/// <item><see cref="Hintergrund"/>: Handy im Hintergrund (der Lern-Start meldet <c>NotificationApplicationPaused</c>).</item>
/// <item><see cref="Oeffnen"/>: "Spielen" aus der Seitenwahl (Seite "game" hat wie in der App keine Seite, sie startet die Stadt).</item>
/// </list>
/// </summary>
internal static class SpielTeil
{
    /// <summary>Seiten-Kennung des Spiels (wie <c>Seiten.Spiel</c> der App).</summary>
    public const string Seite = "game";

    /// <summary>Oeffnet die Stadt im selben Prozess (setzt der Lern-Start); null = kein Lern-Start da.</summary>
    public static Action? Oeffnen { get; set; }

    /// <summary>Wie <c>Programmende.VorDemAbgleich</c> der App, vor <see cref="Zustand.Beenden"/> (Weisung P7-17, Sammelliste 385).</summary>
    public static void VorDemEnde()
    {
        StadtSpiel.AlleFreiHalten();
        Spielschlange.AlleLeeren();
    }

    /// <summary>
    /// Wie <c>leben.Deactivated</c> (Hintergrund) der App: frei Gegangenes als Halt, alle Spielschritte, offene Eingaben speichern.
    /// Android kann die App im Hintergrund ohne weiteres Ereignis beenden.
    /// </summary>
    public static void Hintergrund()
    {
        VorDemEnde();
        Zustand.EingabenSpeichern();
    }

    private static readonly Lock SperreLock = new();
    private static PyObjekt? _inhalt;
    private static Stadt? _stadt;

    /// <summary>
    /// Wie <c>SpielStart.EntfernenSperre</c> der App: Text mit dem Namen der Stadt, wenn die Figur des aktiven Spielstands in der
    /// Stadt des Pakets <paramref name="kennung"/> ist, sonst null. Liest den Spielstand aus lernplattform.db, nachdem alle
    /// Spielschritte geschrieben sind.
    /// </summary>
    public static string? Sperre(string kennung)
    {
        try
        {
            Spielschlange.AlleLeeren();
            PyObjekt inhalt;
            Stadt stadt;
            lock (SperreLock)
            {
                if (_inhalt is null || _stadt is null)
                {
                    // dasselbe Rezept wie der Spiel-Teil (SpielGrundlage.Laden), ohne Grafik
                    var breit = SpielGrundlage.Breit(Quelle.Lesen);
                    var fassung = SpielGrundlage.Fassung(Quelle.Lesen, breit);
                    var roh = SpielGrundlage.Inhalt(Quelle.Lesen, fassung, breit, SpielGrundlage.Projekte(Quelle.Lesen));
                    _stadt = fassung.StadtFuer(roh);
                    _inhalt = _stadt.Inhalt;
                }
                inhalt = _inhalt;
                stadt = _stadt;
            }
            var geraet = OS.GetName() == "Android" ? "Handy" : "PC";
            var ablauf = new Spielverwaltung(Zustand.Schreiber, geraet, inhalt, fachrichtung: Core.Pruefung.Ausbildung.Aktuell(Zustand.Schreiber),
                abschnitt: Zustand.SpielAbschnitt).Ablauf;
            if (ablauf is null || ablauf.Stand.Profil is null)
            {
                return null;
            }
            return Stadt.StadtVon(stadt.OrtGlobal(ablauf.Stand)) == kennung
                ? Core.Texte.ZugTexte.Format(Core.Texte.ZugTexte.EntfernenGesperrt, Stadt.StadtName(ablauf.Stand, kennung))
                : null;
        }
        catch (Exception fehler) when (fehler is IOException or InvalidDataException or Microsoft.Data.Sqlite.SqliteException or SpielFehler or KeyNotFoundException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben("Pakete > Entfernen: Spiel nicht gelesen: " + fehler.GetType().Name);
            return null;
        }
    }
}
