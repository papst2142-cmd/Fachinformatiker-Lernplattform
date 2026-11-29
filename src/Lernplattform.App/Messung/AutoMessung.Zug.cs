using System.Globalization;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Spiel;

namespace Lernplattform.Messung;

/// <summary>
/// Welle A 1.22.0 (V2 „Zug sichtbar“, Weisung P12-466, A7): die Durchfahrt in den Grenzen der Grafikstufe. Ein frisches Spiel in
/// Stadt 1 mit Fahrplan, die naechste Durchfahrt sofort; je Bild, solange der Zug zu sehen ist (Einfahrt und Halt), die Kamera
/// nah am Bahnsteig in vier Richtungen. Teuerstes Bild unter den Grenzen der Stufe, der Zug in genau einem Aufruf; beim Halt die
/// Zaehlung ohne Grafikkarte gleich dem Gezeichneten.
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
            var k = fl.AktuelleKamera!;
            fl.KameraAufFigur();
            k.Setzen(bahn.Mitte.X, bahn.Mitte.Y);
            (long D, int A, string Wo) teuerst = (-1, 0, "");
            var aufrufe = 0;
            var bilder = 0;
            var zugAufrufe = new HashSet<int>();
            var zaehlungGleich = (bool?)null;
            var richtungen = new[] { 0f, 90f, 180f, 270f };
            for (var i = 0; i < 400 && (bilder == 0 || spiel.ZugVorne is not null); i++)
            {
                k.Drehung = richtungen[i % 4];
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
                if (zaehlungGleich is null && spiel.ZugVorne == bahn.HaltVorne && fl.InstancingDa)
                {
                    var w = Grafikstufen.Werte(stufe);
                    var szene = spiel.Szene;
                    var fest = new Core.Stadtbau.StadtbauGrenzen.Draussen(szene, szene.Vorbereiten()).Bild(fl.LetzteSichtProj, fl.LetzterAbstand, werte: w);
                    var bewegt = Core.Stadtbau.StadtbauSpiel.Bewegt(spiel, w.Fern(fl.LetzterAbstand), StadtFlaeche.AutosHoechstens, halb: w.AutosHalb);
                    zaehlungGleich = (fest.Dreiecke + bewegt.Dreiecke, fest.Aufrufe + bewegt.Aufrufe) == (d, a);
                    if (zaehlungGleich == false)
                    {
                        Messwerte.Notiere(string.Create(inv, $"  FEHLER: {name}: Zaehlung ohne Grafikkarte {fest.Dreiecke + bewegt.Dreiecke}/{fest.Aufrufe + bewegt.Aufrufe}, gezeichnet {d}/{a}"));
                    }
                }
            }
            Messwerte.Notiere(string.Create(inv,
                $"{name}: {bilder} Bilder mit Zug, teuerstes {teuerst.Wo}: {teuerst.D} Dreiecke, hoechstens {aufrufe} Zeichenaufrufe (Grenzen {grenzeD}, {grenzeA}); Aufrufe des Zugs {string.Join("/", zugAufrufe)}; Zaehlung ohne Grafikkarte {(zaehlungGleich is null ? "nicht verglichen" : zaehlungGleich.Value ? "gleich" : "ANDERS")}"));
            if (bilder == 0 || teuerst.D > grenzeD || aufrufe > grenzeA || zugAufrufe.Count != 1 || !zugAufrufe.Contains(1) || zaehlungGleich == false)
            {
                Messwerte.Notiere(string.Create(inv, $"  FEHLER: {name}: {bilder} Bilder, {teuerst.D} Dreiecke, {aufrufe} Aufrufe (Grenzen {grenzeD}, {grenzeA}), Aufrufe des Zugs {string.Join("/", zugAufrufe)}"));
                return 1;
            }
            return 0;
        }
        finally
        {
            seite.SpielSetzen(vorher);
            await fl.NaechstesBildAsync();
        }
    }
}
