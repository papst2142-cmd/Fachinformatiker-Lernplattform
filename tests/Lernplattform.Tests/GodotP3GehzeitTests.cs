using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// P3 Welle 3a, Godot-Gegenprobe der Spielzeit (Plan P3-01 Abschnitt 7), seit A 1.62.0 Nicos Ziel aus Weisung P12-876 ("das ein Tag
/// dadurch 24 min geht"): ueber den Weg des Godot-Teils (<see cref="SpielAnbindung.Takt"/> in festen Bildern von 1/60 s, Gehtaste
/// gehalten, aufrecht, draussen im Kreis) im Hoechsttempo der 3D-Figur <see cref="FigurGang.HoechstMs"/> = 3,0 m/s braucht die Figur
/// von 07:00 bis 20:00 genau 1 440 s = 24 min echte Gehzeit. Toleranz nur die Rundung: die angefangene Zelle am Ende jedes Halts
/// (je Halt hoechstens eine Zelle = 2,5 m = 5/6 s). Mit Stadt 1 Fassung 8 (aktiv, Uhr 65 je 144); Gegenprobe: dieselbe Rechnung mit
/// der Uhr der Fassung 7 (13 je 105) ergaebe 87,5 min.
/// </summary>
public sealed class GodotP3GehzeitTests
{
    private const double Bild = 1.0 / 60;

    [Fact]
    public void Tag_07Bis20_Gleich24MinutenGehen_Bei3ms_ImGodotTakt()
    {
        using var ordner = new TempOrdner();
        var g = SpielGrundlage.Laden(p => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null);
        var a = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", g, sperre: Vorgaenge.Sperren);
        a.Verwaltung.NeuerLauf(1);
        a.Verwaltung.Ablauf!.Profil("Gehzeit", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        a.Beenden();
        var k = SpielAnbindung.Oeffnen(ordner.Pfad, "PC", g, sperre: Vorgaenge.Sperren);
        var spiel = k.Spiel!;
        Assert.Equal(new Gehuhr(StadtbauFassung8Tests.Minuten, StadtbauFassung8Tests.Schritte), spiel.Stadt.Gehuhr);
        // Hoechsttempo der 3D-Figur draussen (B2P-31 F1 = a), so wie Haupt.Spiel es dem Kern gibt
        spiel.TempoFaktor = FigurGang.WegFaktor(innen: false);
        var tempo = StadtSpiel.Tempo * spiel.TempoFaktor;
        Assert.Equal(FigurGang.HoechstMs * StadtSzene.Meter, tempo, 5);
        if (spiel.ImInnenraum)
        {
            spiel.Verlassen();
        }
        Assert.False(spiel.ImInnenraum);
        Assert.Equal(420, spiel.Jetzt.Uhr);
        var start = spiel.Jetzt.Uhr;
        const double soll = 24 * 60;
        // Gegenprobe Rechnung: ganzer Tag = 780 Minuten = 1 728 Zellen = 4 320 m = 1 440 s; mit der Uhr der Fassung 7 6 300 Zellen
        Assert.Equal(780, spiel.Stadt.Gehminuten(0, (long)Math.Round(soll * tempo / spiel.Stadt.Zelle)));
        Assert.Equal(87.5, new Gehuhr(13, 105).Schritte * 780 / 13 * spiel.Stadt.Zelle / tempo / 60, 3);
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
                if (Math.Abs(weg - (tempo * Bild)) > 1e-4)
                {
                    gestossen++;
                }
                gehzeit += weg / tempo;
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
        // Ende im letzten Abschnitt: 1 440 s liegen zwischen dem vorletzten Halt und dem letzten (mit der Toleranz je Halt:
        // hoechstens eine angefangene Zelle = Stadt.Zelle / Tempo)
        var toleranz = halte * spiel.Stadt.Zelle / tempo;
        Assert.True(spiel.Jetzt.Uhr >= Tageslicht.NachtAb, string.Create(CultureInfo.InvariantCulture, $"Uhr {spiel.Jetzt.Uhr} nach {halte} Halten"));
        Assert.True(davor <= soll + 1e-6 && soll - toleranz <= vorher + 1e-6,
            string.Create(CultureInfo.InvariantCulture, $"Gehzeit bis 20:00 zwischen {davor:0.00} und {vorher:0.00} s, Halte {halte}, Start {start}, nicht frei {gestossen}"));
    }
}
