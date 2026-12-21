using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.58.0 (Weisungen P12-747 und P12-753, Nico 10.12.2026 "C aber 15min nicht 13min", Sammelliste 560): Spielzeit.
/// Abnahmesaetze (Plan P3 Fassung 4, Abschnitt 7): A1 die Uhr laeuft nur beim Gehen draussen; A2 ein Tag 07:00-20:00 = genau
/// 15 Minuten reines Gehen (6 300 Schritte bei 7 Schritten je Sekunde); A3 13 Minuten je 105 Schritte ganzzahlig ohne Drift
/// (viele kurze Wege = ein langer Weg); A4 dieselbe Regel fuer freies Gehen, Wege per Karte und den Fussanteil des Busses, der
/// Bus bleibt doppelt so schnell wie Gehen (Nico Frage 1 = a). Bis die neue Stadt-Fassung kommt (Nummer nach A 1.57.1),
/// pruefen die Tests eine Kopie der Fassung 6 mit der neuen Uhr; Gegenprobe: dieselbe Fassung ohne Nenner = 1 Minute je Schritt.
/// </summary>
public sealed class SpielGehuhrTests
{
    private static readonly Gehuhr Neu = new(13, 105);

    private static byte[]? Lesen(string pfad)
    {
        var datei = Path.Combine(Pfade.Wurzel, pfad);
        return File.Exists(datei) ? File.ReadAllBytes(datei) : null;
    }

    /// <summary>Fassung 6 frisch geladen; mit <paramref name="neu"/> die Uhr 13 je 105 (wie die kommende Fassung).</summary>
    private static StadtSpiel Spiel(bool neu)
    {
        var f = AktiveFassung.LadenNummer(Lesen, 6);
        if (neu)
        {
            var uhr = (PyObjekt)f.Stadtdaten["uhr"]!;
            Py.Setzen(uhr, "minuten_je_schritt", 13L);
            Py.Setzen(uhr, Gehuhr.NennerSchluessel, 105L);
        }
        var inhalt = f.MitKarte(SpielInhaltTests.Inhalt);
        return new StadtSpiel(f.StadtFuer(inhalt), SpielQuestTests.AllesErledigt(inhalt), null, SpielInnenraumTests.Innenraeume.Value);
    }

    [Fact]
    public void Tag_6300Schritte_Genau780Minuten_InJederTeilung()
    {
        // A2/A3: ein Weg, Einzelschritte, feste und zufaellige Teilung
        Assert.Equal(780, Neu.Kosten(0, 6300));
        long summe = 0;
        for (long s = 0; s < 6300; s++)
        {
            summe += Neu.Kosten(s, 1);
        }
        Assert.Equal(780, summe);
        var zufall = new Random(560);
        for (var runde = 0; runde < 50; runde++)
        {
            long vorher = 0;
            long minuten = 0;
            while (vorher < 6300)
            {
                var n = Math.Min(6300 - vorher, zufall.Next(1, 400));
                minuten += Neu.Kosten(vorher, n);
                vorher += n;
            }
            Assert.Equal(780, minuten);
        }
        // Gegenprobe: jeden Weg fuer sich abrunden driftet (6 300 Einzelschritte = 0 Minuten)
        Assert.Equal(0, Enumerable.Range(0, 6300).Sum(_ => 13L * 1 / 105));
        // 15 Minuten = 900 s bei 7 Schritten je Sekunde (Tempo 3,5, Zelle 0,5)
        Assert.Equal(6300, (long)(StadtSpiel.Tempo / 0.5 * 900));
    }

    [Fact]
    public void Gehuhr_OhneNenner_WieBisher()
    {
        // alte Fassungen: n Schritte = n x Minuten, bitgleich; Bus wie bis A 1.58.0
        foreach (var (m, n) in new[] { (1L, 0L), (1L, 1L), (1L, 128L), (2L, 37L) })
        {
            Assert.Equal(m * n, new Gehuhr(m, 1).Kosten(12345, n));
        }
        Assert.Equal(Busfahrt.MinutenJeZelleBus, Gehuhr.EineMinuteJeSchritt.BusMinutenJeZelle);
        Assert.Equal(Busfahrt.MinutenJeZelleBus, new Gehuhr(2, 1).BusMinutenJeZelle);
        // Nico Frage 1 = a: der Bus doppelt so schnell wie Gehen, 13 Minuten je 210 Zellen
        Assert.Equal(13.0 / 210, Neu.BusMinutenJeZelle);
        Assert.Equal(13.0 / 105, 2 * Neu.BusMinutenJeZelle, 12);
        Assert.Equal(0, Neu.Kosten(5, 0));
        Assert.Equal(0, Neu.Kosten(5, -3));
    }

    [Fact]
    public void Stadt_Viele_kurze_Wege_Tag_endet_um_20_Uhr()
    {
        // A3 im Spielstand: 6 300 Schritte in Wegen zu 37 frei gegangenen Schritten = 07:00 + 780 Minuten = 20:00
        var s = Spiel(neu: true);
        Assert.Equal(13, s.Stadt.MinutenJeSchritt);
        Assert.Equal(105, s.Stadt.SchritteJeMinuten);
        var beginn = s.Jetzt.Uhr;
        Assert.Equal(420, beginn);
        long gegangen = 0;
        while (gegangen < 6300)
        {
            var n = Math.Min(37, 6300 - gegangen);
            Assert.True(s.Stadt.Laufen(s.Ablauf, n).Ok);
            gegangen += n;
            Assert.Equal(gegangen, s.Stadt.SchritteHeute(s.Ablauf.Stand));
            Assert.Equal(beginn + (gegangen * 13 / 105), s.Jetzt.Uhr);
        }
        Assert.Equal(1200, s.Jetzt.Uhr);
        Assert.Equal("20:00", Stadt.Uhrzeit(s.Jetzt.Uhr));
    }

    [Fact]
    public void Stadt_OhneNenner_Gegenprobe_EineMinuteJeSchritt()
    {
        var s = Spiel(neu: false);
        Assert.Equal(1, s.Stadt.SchritteJeMinuten);
        var beginn = s.Jetzt.Uhr;
        Assert.True(s.Stadt.Laufen(s.Ablauf, 37).Ok);
        Assert.True(s.Stadt.Laufen(s.Ablauf, 37).Ok);
        Assert.Equal(beginn + 74, s.Jetzt.Uhr);
    }

    [Fact]
    public void Wege_per_Karte_und_freies_Gehen_rechnen_gleich()
    {
        // A4: ein Weg per Karte kostet dieselben Minuten wie die gleichen Schritte frei gegangen (gleicher Stand davor)
        var karte = Spiel(neu: true);
        var frei = Spiel(neu: true);
        Assert.True(karte.Stadt.Laufen(karte.Ablauf, 50).Ok);
        Assert.True(frei.Stadt.Laufen(frei.Ablauf, 50).Ok);
        var ziel = karte.Stadt.Orte(karte.Ablauf.Stand).Select(o => Py.Str(o["id"]))
            .First(id => karte.Stadt.Weg(karte.Jetzt.Ort, id) is { Schritte: > 20 });
        var schritte = karte.Stadt.Weg(karte.Jetzt.Ort, ziel)!.Schritte;
        Assert.Equal(Neu.Kosten(50, schritte), karte.MinutenVon(karte.Jetzt.Ort, ziel, 50));
        var uhrKarte = karte.Jetzt.Uhr;
        Assert.True(karte.Stadt.Gehen(karte.Ablauf, ziel).Ok);
        Assert.True(frei.Stadt.Laufen(frei.Ablauf, schritte).Ok);
        Assert.Equal(frei.Jetzt.Uhr, karte.Jetzt.Uhr);
        Assert.Equal(uhrKarte + Neu.Kosten(50, schritte), karte.Jetzt.Uhr);
        Assert.Equal(karte.Stadt.SchritteHeute(karte.Ablauf.Stand), frei.Stadt.SchritteHeute(frei.Ablauf.Stand));
    }

    [Fact]
    public void Bus_bleibt_doppelt_so_schnell_wie_Gehen()
    {
        // Nico P12-753 Frage 1 = a, Chat P12-763 Frage 1 = b: ob der Bus lohnt, entscheidet die neue Uhr in Bruchteilen von
        // Minuten im selben Verhaeltnis wie heute; in Stadt 1 Fassung 6 lohnt er bei denselben 4 Wegen wie mit der alten Uhr.
        // Anzeige und Buchung bleiben ganze Minuten (der Bus zeigt nie mehr Minuten als zu Fuss).
        var alt = Spiel(neu: false);
        var neu = Spiel(neu: true);
        var orte = neu.Szene.Orte.Select(o => o.Id).ToList();
        var lohntAlt = new List<string>();
        var lohntNeu = new List<string>();
        foreach (var von in orte)
        {
            foreach (var nach in orte.Where(o => o != von))
            {
                if (alt.BusLohntVon(von, nach, alt.Stadt.Beginn) is not null)
                {
                    lohntAlt.Add($"{von}->{nach}");
                }
                if (neu.BusLohntVon(von, nach, neu.Stadt.Beginn) is { } z)
                {
                    lohntNeu.Add($"{von}->{nach}");
                    Assert.True(z.Bus <= z.ZuFuss, $"{von}->{nach}: Bus {z.Bus}, zu Fuss {z.ZuFuss}");
                }
            }
        }
        Assert.Equal(4, lohntAlt.Count);
        Assert.Equal(lohntAlt, lohntNeu);
    }

    [Fact]
    public void Bus_Gegenprobe_ganze_Minuten_verliert_Wege()
    {
        // Gegenprobe zu Frage 1 = b: entschiede der Bus mit der neuen Uhr in ganzen Minuten (Stand Meldung P3-05), lohnte er nur
        // bei 2 der 4 Wege. Gerechnet aus denselben Plaenen (Plan.Minuten gegen die Gehminuten).
        var neu = Spiel(neu: true);
        var orte = neu.Szene.Orte.Select(o => o.Id).ToList();
        var ganz = 0;
        foreach (var von in orte)
        {
            foreach (var nach in orte.Where(o => o != von))
            {
                if (neu.BusLohntVon(von, nach, neu.Stadt.Beginn) is { } z && z.Bus < z.ZuFuss)
                {
                    ganz++;
                }
            }
        }
        Assert.Equal(2, ganz);
    }

    [Fact]
    public void Formatversion_8_nur_mit_Nenner()
    {
        var f = AktiveFassung.LadenNummer(Lesen, 6);
        var ohne = StadtFassung.FormatFuer(f.Stadtdaten, f.Karte, f.Innenraeume, f.Licht is not null);
        Assert.Equal(6, ohne);
        Assert.False(Gehuhr.HatNenner(f.Stadtdaten));
        Py.Setzen((PyObjekt)f.Stadtdaten["uhr"]!, Gehuhr.NennerSchluessel, 105L);
        Assert.True(Gehuhr.HatNenner(f.Stadtdaten));
        Assert.Equal(8, StadtFassung.FormatFuer(f.Stadtdaten, f.Karte, f.Innenraeume, f.Licht is not null));
        // S 0.83.0 (P12-1037): hoechste Nummer 9 (neue Tuer-Farbe); die Uhr bleibt bei 8
        Assert.Equal(9, StadtFassung.FormatVersion);
    }
}
