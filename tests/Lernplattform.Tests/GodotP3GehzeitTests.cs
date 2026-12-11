using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// P3 Welle 3a, Godot-Gegenprobe der Spielzeit (Nico P12-747 "15 Minuten Gehen = ein Tag", Plan P3-01 Abschnitt 7): ueber den Weg
/// des Godot-Teils (<see cref="SpielAnbindung.Takt"/> in festen Bildern von 1/60 s, Gehtaste gehalten, aufrecht, draussen im Kreis)
/// braucht die Figur von 07:00 bis 20:00 genau 900 s echte Gehzeit. Toleranz nur die angefangene Zelle am Ende jedes Halts
/// (je Halt hoechstens eine Zelle = 1/7 s). Mit Stadt 1 Fassung 7 (aktiv); Gegenprobe Fassung 6 waere 1 Minute je Schritt.
/// </summary>
public sealed class GodotP3GehzeitTests
{
    private const double Bild = 1.0 / 60;

    [Fact]
    public void Tag_07Bis20_Gleich900SekundenGehen_ImGodotTakt()
    {
        using var ordner = new TempOrdner();
        var g = SpielGrundlage.Laden(p => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null);
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", g, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Gehzeit", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        a.Beenden();
        var k = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", g, sperre: Vorgaenge.Sperren);
        var spiel = k.Spiel!;
        Assert.Equal(new Gehuhr(13, 105), spiel.Stadt.Gehuhr);
        if (spiel.ImInnenraum)
        {
            spiel.Verlassen();
        }
        Assert.False(spiel.ImInnenraum);
        Assert.Equal(420, spiel.Jetzt.Uhr);
        var start = spiel.Jetzt.Uhr;
        var gehzeit = 0.0;
        var halte = 0;
        var drehung = 0f;
        double vorher = 0, davor = 0;
        var gestossen = 0;
        while (spiel.Jetzt.Uhr < Tageslicht.NachtAb && halte < 400)
        {
            davor = gehzeit;
            // 10 s im Kreis gehen (je Bild 6 Grad: Kreis mit rund 0,6 Halbmesser), dann loslassen, bis der Halt geschrieben ist
            for (var i = 0; i < 600; i++)
            {
                var x0 = spiel.FigurX;
                var z0 = spiel.FigurZ;
                k.Takt(Bild, 1, 0, drehung);
                drehung = (drehung + 6f) % 360f;
                var weg = Math.Sqrt(((spiel.FigurX - x0) * (spiel.FigurX - x0)) + ((spiel.FigurZ - z0) * (spiel.FigurZ - z0)));
                // Gehzeit = gegangene Strecke / Tempo (ein freies Bild = 1/60 s; streift die Figur am Anfang eine Wand, zaehlt nur
                // ihr echter Weg, sonst waere die Uhr scheinbar zu langsam)
                if (Math.Abs(weg - (StadtSpiel.Tempo * Bild)) > 1e-3)
                {
                    gestossen++;
                }
                gehzeit += weg / StadtSpiel.Tempo;
            }
            vorher = gehzeit;
            for (var i = 0; i < 30; i++)
            {
                k.Takt(Bild, 0, 0, drehung);
            }
            halte++;
        }
        k.Beenden();
        // die Figur geht fast immer frei (nur am Start streift sie kurz eine Hauswand)
        Assert.True(gestossen < 60, $"{gestossen} Bilder nicht frei");
        // Ende im letzten Abschnitt: 900 s liegen zwischen dem vorletzten Halt und dem letzten (mit der Toleranz je Halt)
        var toleranz = halte / 7.0;
        Assert.True(spiel.Jetzt.Uhr >= Tageslicht.NachtAb, string.Create(CultureInfo.InvariantCulture, $"Uhr {spiel.Jetzt.Uhr} nach {halte} Halten"));
        Assert.True(davor <= 900 + 1e-6 && 900 - toleranz <= vorher + 1e-6,
            string.Create(CultureInfo.InvariantCulture, $"Gehzeit bis 20:00 zwischen {davor:0.00} und {vorher:0.00} s, Halte {halte}, Start {start}, nicht frei {gestossen}"));
    }
}
