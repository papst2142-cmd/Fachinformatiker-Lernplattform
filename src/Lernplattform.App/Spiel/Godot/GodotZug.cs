using Lernplattform.GodotTeil;
using Lernplattform.Programm;

namespace Lernplattform.Spiel.Godot;

/// <summary>
/// A 1.67.0 (Weisung GU-45b Punkt 1 = a, Nico: Zugreise ins Godot-Spiel, erst dann das alte Spiel loeschen): die Uebergabe nennt
/// den Fahrplan am Bahnhof (dieselbe Liste wie bisher, <see cref="SpielZug.Fahrplan(Func{string, bool})"/>) und die geladenen
/// Paket-Staedte mit ihrer Stadt-Datei (<c>PaketVerwaltung.Staedte</c>). Das Spiel baut die Stadt selbst (gleiche Pruefung wie die
/// App) und faehrt mit dem Zug hin und zurueck; Laden und Suchen von Paketen (Netz, Rueckfrage am Handy) macht die App nach der
/// Runde (<see cref="SpielZug.GodotKnopfAsync"/>) und startet das Spiel gleich wieder.
/// </summary>
public static class GodotZug
{
    public static Uebergabe MitFahrplan(this Uebergabe u, string fahrplanZeile = "")
    {
        var verwaltung = PaketDienst.Verwaltung;
        return u with
        {
            Fahrplan = SpielZug.Fahrplan(_ => true),
            PaketStaedte = [.. verwaltung.Staedte().Select(s => new PaketStadtDatei(s.Kopf.Kennung, s.Kopf.Name, s.Kopf.Stand, s.Datei))],
            FahrplanZeile = fahrplanZeile,
        };
    }
}
