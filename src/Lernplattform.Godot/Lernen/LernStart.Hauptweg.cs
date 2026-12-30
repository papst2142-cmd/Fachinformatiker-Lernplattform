using Godot;
using Lernplattform.Core.Hilfe;
using Lernplattform.GodotLernen.Seiten;
using Lernplattform.Programm;

namespace Lernplattform.GodotLernen;

/// <summary>
/// U1-4 (EE-W34): der Hauptweg des Programms ohne Avalonia. "Lernen" auf dem Startbildschirm oeffnet den Lernteil wie das Fenster der
/// App (Seitenwahl mit Rahmen, erste Seite "Start"/Dashboard), der Rundgang haengt an "Rundgang starten", und danach laeuft der
/// Startablauf der App (StartAblaufAsync): Frage nach der Fachrichtung bzw. Vergleich des Merkers, Rundgang wenn faellig, Rueckfrage
/// zum Fachrichtungs-Paket. Nur ohne Probe-Schalter; alle Proben behalten ihren Weg.
/// </summary>
public partial class LernStart
{
    private Seitenwahl? _wahl;

    /// <summary>Hauptweg statt Probe-Weg: das Programm ohne Uebergabe der alten App und ohne Probe-Schalter.</summary>
    private bool HauptwegGewuenscht(bool programm) => programm && _appOrdner is null && _args.Length == 0;

    /// <summary>
    /// Probe des Hauptwegs: mit <c>LERNPLATTFORM_HAUPTWEG_PROBE=1</c> tippt der Start selbst auf "Lernen" (ohne Schalter nach "--",
    /// denn jeder Schalter dort fuehrt zu den Proben bzw. zur Stadt, StartSzene).
    /// </summary>
    private static bool HauptwegProbe => System.Environment.GetEnvironmentVariable("LERNPLATTFORM_HAUPTWEG_PROBE") == "1";

    /// <summary>
    /// U6 (EE-W34, Job M3): Update wie die App, die UpdateDienst.Starten mit ihrem ersten Bild ruft. Im Programm ist das erste Bild
    /// der Startbildschirm "Lernen | Spielen": die Pruefung des letzten Updates (Zeile "Update auf X abgeschlossen" in update.log,
    /// Fenster "Update nicht abgeschlossen") und die Suche laufen darum schon dort, nicht erst nach "Lernen" (vorher fehlten sie
    /// ganz, wer gleich "Spielen" tippte oder nichts tippte; Lauf 52174722919: 0 statt 3 abgeschlossene Updates). Dialoge liegen auf
    /// einer eigenen Ebene ueber allem (Dialoge.Zeigen), der Lern-Start bleibt auch bei offener Stadt im Baum. In der Probe des
    /// Hauptwegs nie ins Netz.
    /// </summary>
    private void UpdateStarten()
    {
        UpdateFenster.Wirt = this;
        UpdateDienst.Anzeige = (titel, text, knoepfe) => Dialoge.Zeigen(this, _palette, titel, text, knoepfe);
        UpdateDienst.Ende = () => GodotEnde.Beenden(GetTree());
        UpdateDienst.Aus = HauptwegProbe;
        GD.Print("HAUPTWEG update gestartet aus=" + (HauptwegProbe ? "ja" : "nein"));
        UpdateDienst.Starten();
    }

    private async Task HauptwegZeigen()
    {
        var wahl = new Seitenwahl(_palette);
        _wahl = wahl;
        var rahmen = wahl.Rahmen("dashboard", () => GodotEnde.Beenden(GetTree()));
        if (rahmen is null)
        {
            return;
        }
        RundgangEbene.Anbinden(wahl, this, _palette);
        wahl.Neugebaut += neu =>
        {
            // Schrift/Farbe: der Rahmen wird an derselben Stelle neu gebaut; eine offene Bildschirmtastatur gilt auch fuer den neuen
            // Rahmen (EE-W51 Fund 2: _Process setzt sie im naechsten Bild neu)
            _lernSeite = neu;
            _tastatur = -1;
        };
        FachrichtungsPaketDienst.Anzeige = (titel, text, knoepfe) => Dialoge.Zeigen(this, _palette, titel, text, knoepfe);
        FachrichtungsPaketDienst.DialogOffen = () => Dialoge.Offen > 0;
        // U6 (EE-W34): Linux-Verknuepfung wie die App (Rueckfrage beim Start, Knopf in der Karte Updates)
        VerknuepfungDienst.Anzeige = UpdateDienst.Anzeige;
        VerknuepfungDienst.Aus = HauptwegProbe;
        _lernSeite = rahmen;
        AddChild(rahmen);
        SeiteZeigen(lernen: true);
        GD.Print("HAUPTWEG seitenwahl dashboard");
        await StartAblaufAsync(wahl);
    }

    /// <summary>StartAblaufAsync der App: bei nur lesbaren Einstellungen erscheint nichts von selbst.</summary>
    private async Task StartAblaufAsync(Seitenwahl wahl)
    {
        try
        {
            var schritte = await AusbildungFrage.Ablauf(Zustand.Einstellungen.NurAnzeige, false, () => Zustand.Werte,
                () => Task.Run(() =>
                {
                    var lernstand = Zustand.Lernstand;
                    var schreiber = Zustand.Schreiber;
                    return new StartLage(Einrichten.HatDaten(lernstand.Pfad), lernstand.NurLesenGrund is null,
                        Core.Pruefung.Ausbildung.Gewaehlt(schreiber), Core.Pruefung.Ausbildung.Gespeichert(schreiber));
                }),
                async () =>
                {
                    await AusbildungAblauf.FrageAsync(this, _palette);
                    // A 1.68.3 wie die App (Neu nach der Frage): gewaehlte Fachrichtung gleich zeigen, sonst die Seite neu
                    if (!wahl.SichtPruefen())
                    {
                        wahl.Zeige(wahl.Aktuell);
                    }
                },
                async () =>
                {
                    await AusbildungAblauf.VergleichenAsync(this, _palette);
                    wahl.Zeige(wahl.Aktuell);
                },
                async () => await RundgangEbene.Starten(this, _palette));
            GD.Print("HAUPTWEG startablauf " + schritte);
            // Welle A 1.5.0 (Weisung P12-358, Nico 1a): fehlen der gewaehlten Fachrichtung die Inhalte, einmal die Rueckfrage
            await FachrichtungsPaketDienst.BeimStartAsync();
            // Phase 6 W2 (maybe_ask_shortcut) wie die App: unter Linux im AppImage einmal fragen, 400 ms nach dem Rundgang, sonst nach 2,5 s
            if (VerknuepfungDienst.Unterstuetzt)
            {
                await Task.Delay(schritte.Rundgang ? 400 : 2500);
                await VerknuepfungDienst.StartFrageAsync();
            }
        }
        catch (Exception fehler)
        {
            Core.Diagnose.Fehlerprotokoll.Schreiben(fehler);
        }
    }
}
