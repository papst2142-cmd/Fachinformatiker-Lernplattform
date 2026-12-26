using System.Text.Json.Nodes;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;

namespace Lernplattform.GodotTeil;

/// <summary>
/// Eine Engine U5 A2 (Plan GU-109): was die App heute nach einer Runde des Spiels mit der Rueckgabe macht
/// (<c>MainView.GodotSpielAsync</c>, Punkte 1 bis 4), macht die eine App gleich, im selben Prozess. Einstellungen nur ueber
/// <see cref="Einstellungen.Aendern"/>, die Datei bleibt dieselbe. Die Wege in den Lernteil (Punkt 5) und der Fahrplan-Knopf
/// (Punkt 6) gehen an den Lern-Start zurueck (<see cref="Ergebnis"/>), der sie oeffnet bzw. ausfuehrt. Ohne Godot (Tests).
/// <para>Liegt bei der Lern-Oberflaeche (<c>Lernen/</c>), nicht beim Spiel: das Spiel schreibt einstellungen.json nie
/// (<c>ControllerTests.GodotSpiel_SchreibtEinstellungenNie</c>), der eine Schreiber ist wie bisher die App-Seite.</para>
/// </summary>
public static class StadtRueckgabe
{
    /// <summary>Was nach der Runde noch zu tun bleibt und was gespeichert wurde (fuer Probezeile und Tests).</summary>
    public sealed record Ergebnis(bool? ControllerGespeichert, bool UmbauGespeichert, bool? KnoepfeGespeichert, LernWeg? LernWeg, string? FahrplanKnopf)
    {
        /// <summary>Eine Zeile fuer die Probe (LERNPROBE stadt rueckgabe …).</summary>
        public string Zeile() =>
            $"controller={Text(ControllerGespeichert)} umbau={(UmbauGespeichert ? "ja" : "nein")} knoepfe={Text(KnoepfeGespeichert)} lernweg={LernWeg?.Art ?? "keiner"} fahrplan={FahrplanKnopf ?? "keiner"}";

        private static string Text(bool? b) => b switch { true => "ja", false => "fehler", null => "nichts" };
    }

    /// <summary>
    /// Verarbeitet die Rueckgabe einer Runde wie die App: 1 Belastung merken, 2 Controller-Wunsch des Spiels uebernehmen,
    /// 3 Umbau-Hinweis gesehen, 4 Knoepfe anordnen. <paramref name="einstellungen"/> ist der eine Schreiber von einstellungen.json.
    /// </summary>
    public static Ergebnis Verarbeiten(string datenordner, Einstellungen einstellungen, Rueckgabe? r)
    {
        // 1 Belastung des letzten Aufenthalts in der Stadt (Karte „Grafik“)
        if (r?.Belastung is { } belastung)
        {
            Belastung.Merken(belastung);
        }
        // 2 die im Spiel belegte Controller-Belegung (Wunsch des Spiels), wie ControllerUebernahme der App
        bool? controller = null;
        try
        {
            controller = Controllerwunsch.Uebernehmen(datenordner, einstellungen.Aendern);
            if (controller == false)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben("Controller-Belegung aus dem Spiel noch nicht gespeichert (Wunsch bleibt liegen)");
            }
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(e);
        }
        var werte = einstellungen.Laden();
        Controllerbelegung.Aktuell = Controllerbelegung.Lesen(werte);
        // 3 den Umbau-Hinweis, den das Spiel gezeigt hat
        var umbau = r?.UmbauGesehen is { } kennung && einstellungen.Aendern(w => Wohnung.UmbauGesehen(w, kennung));
        // 4 Ergebnis von „Knöpfe anordnen“
        bool? knoepfe = null;
        if (r?.Knoepfe is { } k)
        {
            var gueltig = true;
            knoepfe = einstellungen.Aendern(w => gueltig = AnordnenSitzung.Anwenden(w, k));
            if (!gueltig)
            {
                Core.Diagnose.Fehlerprotokoll.Schreiben(new InvalidDataException("Knoepfe anordnen: ungueltiger Eintrag in der Rueckgabe " + k.ToJsonString()));
            }
            if (knoepfe == true)
            {
                KnopfAnordnung.Uebernehmen(einstellungen.Laden());
            }
        }
        return new Ergebnis(controller, umbau, knoepfe, r?.LernWeg, r?.FahrplanKnopf);
    }
}
