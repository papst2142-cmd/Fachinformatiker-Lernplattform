using System.Globalization;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Spiel;

namespace Lernplattform.Messung;

/// <summary>
/// Welle A 1.22.0 (V2 „Zug sichtbar“, Weisung P12-466, A7): die Durchfahrt in den Grenzen der Grafikstufe. Ein frisches Spiel in
/// Stadt 1 mit Fahrplan, die naechste Durchfahrt sofort; je Bild, solange der Zug zu sehen ist (Einfahrt und Halt), die Kamera
/// nah am Bahnsteig in vier Richtungen. Teuerstes Bild unter den Grenzen der Stufe, der Zug in genau einem Aufruf. Die Zeit der
/// Durchfahrt treibt die Messung selbst (0,25 s je Bild), damit Einfahrt, Halt und Weiterfahrt in wenigen Bildern drankommen; die
/// Kamera steht danach wie vorher. Die Zaehlung ohne Grafikkarte mit Zug prueft <c>SpielZugszeneTests</c>.
/// </summary>
public static partial class AutoMessung
{
    private static async Task<int> ZugGrenzenAsync(SpielSeite seite, Grafikstufe stufe)
    {
        var inv = CultureInfo.InvariantCulture;
        var (grenzeD, grenzeA) = Grafikstufen.Grenze(stufe);
        var name = "Spiel: Durchfahrt des Zugs " + GrafikTexte.Name(stufe);
        var fl = seite.Flaeche;
        var vorher = seite.Spiel!;
        var k = fl.AktuelleKamera!;
        var (abstand, zx, zy, zz, drehung, neigung) = (k.Abstand, k.ZielX, k.ZielY, k.ZielZ, k.Drehung, k.Neigung);
        try
        {
            var spiel = Frisch(seite);
            if (spiel.Szene.Zug is not { } bahn)
            {
                Messwerte.Notiere("  FEHLER: " + name + ": Stadt 1 ohne Zug");
                return 1;
            }
            // die Figur am Bahnsteig (die Kamera folgt ihr, solange sich der Zug bewegt)
            spiel.HinstellenFuerTests(bahn.Warteplatz.X, bahn.Warteplatz.Y);
            spiel.Fahrplan = () => [];
            spiel.DurchfahrtJetzt();
            fl.KameraAufFigur();
            k.Setzen(bahn.Mitte.X, bahn.Mitte.Y);
            (long D, int A, string Wo) teuerst = (-1, 0, "");
            var aufrufe = 0;
            var bilder = 0;
            var zugAufrufe = new HashSet<int>();
            var halt = false;
            var richtungen = new[] { 0f, 90f, 180f, 270f };
            for (var i = 0; i < 400 && (bilder == 0 || spiel.ZugVorne is not null); i++)
            {
                k.Drehung = richtungen[i % 4];
                k.Setzen(bahn.Mitte.X, bahn.Mitte.Y);
                spiel.ZugTakt(0.25);
                halt |= spiel.ZugVorne == bahn.HaltVorne;
                await fl.NaechstesBildAsync();
                if (fl.LetzteZugAufrufe == 0)
                {
                    continue;
                }
                bilder++;
                zugAufrufe.Add(fl.LetzteZugAufrufe);
                var (d, a) = (fl.LetzteDreiecke, fl.LetzteZeichenaufrufe);
                aufrufe = Math.Max(aufrufe, a);
                if (d > teuerst.D)
                {
                    teuerst = (d, a, string.Create(inv, $"Front bei {spiel.ZugVorne ?? -1:F2} (Halt {bahn.HaltVorne:F2}), Drehung {k.Drehung:F0}"));
                }
            }
            Messwerte.Notiere(string.Create(inv,
                $"{name}: {bilder} Bilder mit Zug, teuerstes {teuerst.Wo}: {teuerst.D} Dreiecke, hoechstens {aufrufe} Zeichenaufrufe (Grenzen {grenzeD}, {grenzeA}); Aufrufe des Zugs {string.Join("/", zugAufrufe)}; Halt am Bahnsteig {(halt ? "ja" : "NEIN")}"));
            if (bilder == 0 || teuerst.D > grenzeD || aufrufe > grenzeA || zugAufrufe.Count != 1 || !zugAufrufe.Contains(1) || !halt)
            {
                Messwerte.Notiere(string.Create(inv, $"  FEHLER: {name}: {bilder} Bilder, {teuerst.D} Dreiecke, {aufrufe} Aufrufe (Grenzen {grenzeD}, {grenzeA}), Aufrufe des Zugs {string.Join("/", zugAufrufe)}"));
                return 1;
            }
            return 0;
        }
        finally
        {
            seite.SpielSetzen(vorher);
            // nach der Fahrt folgt die Kamera der Figur noch 1,5 s (Nachlauf der Flaeche); erst danach die Kamera zuruecksetzen,
            // sonst schiebt der Nachlauf die naechste Messung (Gesamtansicht der naechsten Stufe) von der Mitte weg
            await Task.Delay(1700);
            await fl.NaechstesBildAsync();
            k.Drehung = drehung;
            k.Neigung = neigung;
            k.Zoomen(k.Abstand / abstand);
            k.Setzen(zx, zz);
            k.ZielY = zy;
            await fl.NaechstesBildAsync();
        }
    }
}
