using System.Text;
using Lernplattform.Core.Diagnose;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// A 1.67.2 (Weisung GU-45al/45am/45an, Meldung GU-76): die Steuerung am Handy haengt nie mehr fest. Nicos Ziel (Lenovo
/// 23.12.2026, A 1.67.1: vor dem Haus keine Bewegung, zwei Daumen zoomten nur, das Auge wirkte nicht): ein Daumen auf dem Stick
/// laesst die Figur immer gehen, egal was vorher mit anderen Fingern geschah. Belegt so: die Kameraregeln (<see cref="KameraFuehrung"/>,
/// ohne Godot) loesen einen Finger, dessen Loslassen nie ankam, sobald das System seine Nummer neu vergibt, bei Fokusverlust und
/// wenn eine Tafel das Loslassen nahm; ein langer Druck (Godot meldet den liegenden Finger noch einmal) bleibt derselbe Finger.
/// Gegenprobe je Fall mit <see cref="KameraFuehrung.OhneLoesung"/> (Stand A 1.67.1): dort bleibt der Stick weg. Dazu die Kuerzung
/// der Berichte an ganzen Zeilen (nie mitten im Wort, mit Hinweis) und die Zeilen der Eingabe-Messung. Den ganzen Weg mit
/// Oberflaeche prueft die Eingabe-Probe im Godot-Prozess (<c>--spieltest --eingabeprobe</c>, Job godot_spiel).
/// </summary>
public sealed class GodotEingabeTests
{
    private static readonly Sticks.Bereich Bereich = new(800, 400, 0, 0);

    private static KameraFuehrung Fuehrung(string ordner, bool ohneLoesung = false)
    {
        var a = GodotP2KameraTests.SpielMitFigur(ordner);
        return new KameraFuehrung(a.Spiel!) { Breite = 800, Hoehe = 400, StickBereichVorgabe = Bereich, OhneLoesung = ohneLoesung };
    }

    /// <summary>Daumen links unten nach oben gezogen: true = er ist der linke Stick und die Figur soll vorwaerts gehen.</summary>
    private static bool StickGeht(KameraFuehrung f, long id)
    {
        f.FingerAuf(id, 100, 350);
        f.FingerBewegt(id, 100, 300);
        var (vor, _) = f.StickGehen(1 / 30.0);
        var geht = f.StickZustand.Links is not null && vor > 0.5;
        f.FingerAb(id, 100, 300);
        return geht;
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void VerlorenesLoslassen_NummerNeuVergeben_StickWiederDa(bool ohneLoesung, bool soll)
    {
        using var ordner = new TempOrdner();
        var f = Fuehrung(ordner.Pfad, ohneLoesung);
        // Finger 3 liegt im Bild; sein Loslassen kommt nie an. Das System vergibt die Nummer 3 neu: Daumen auf den Stick.
        f.FingerAuf(3, 400, 150);
        Assert.Equal(1, f.FingerGemerkt);
        Assert.Equal(soll, StickGeht(f, 3));
        Assert.Equal(soll ? 1 : 0, f.VerloreneLoslassen);
        if (soll)
        {
            Assert.Equal(0, f.FingerGemerkt);
            Assert.True(StickGeht(f, 0));
        }
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LangerDruck_BleibtDerselbeFinger_KeinVerlorenesLoslassen(bool aufDemStick)
    {
        using var ordner = new TempOrdner();
        var f = Fuehrung(ordner.Pfad);
        var (x, y) = aufDemStick ? (100.0, 350.0) : (400.0, 150.0);
        f.FingerAuf(0, x, y);
        if (aufDemStick)
        {
            f.FingerBewegt(0, 100, 300);
        }
        var vorher = f.StickGehen(1 / 30.0);
        // Godot (Android, GodotGestureHandler.onLongPress): derselbe Finger noch einmal als Druck an der Stelle des Aufsetzens
        f.FingerAuf(0, x, y, langerDruck: true);
        Assert.Equal(0, f.VerloreneLoslassen);
        Assert.Equal(vorher, f.StickGehen(1 / 30.0));
        Assert.Equal(aufDemStick, f.StickZustand.Links is not null);
        Assert.Equal(aufDemStick ? 0 : 1, f.FingerGemerkt);
        f.FingerAb(0, x, aufDemStick ? 300 : y);
        Assert.Equal(0, f.FingerGemerkt);
        Assert.True(StickGeht(f, 1));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void TafelNahmDasLoslassen_FingerVerworfen_OhneTippen(bool ohneLoesung, bool soll)
    {
        using var ordner = new TempOrdner();
        var f = Fuehrung(ordner.Pfad, ohneLoesung);
        f.FingerAuf(5, 400, 150);
        // die Tafel liegt darueber und nimmt das Loslassen: der Godot-Teil zieht es nach (Haupt.LoslassenNachziehen), ausser im
        // alten Stand
        if (!ohneLoesung)
        {
            Assert.True(f.FingerVerwerfen(5));
            Assert.False(f.FingerVerwerfen(5));
            // kommt das Loslassen spaeter doch noch, tippt es nicht
            Assert.False(f.FingerAb(5, 400, 150));
        }
        Assert.Equal(soll, StickGeht(f, 0));
    }

    [Theory]
    [InlineData(false, true)]
    [InlineData(true, false)]
    public void Fokusverlust_WaehrendStick_AllesLos(bool ohneLoesung, bool soll)
    {
        using var ordner = new TempOrdner();
        var f = Fuehrung(ordner.Pfad, ohneLoesung);
        f.FingerAuf(0, 100, 350);
        f.FingerBewegt(0, 100, 300);
        Assert.NotNull(f.StickZustand.Links);
        // Systemgeste nimmt den Fokus: der Godot-Teil ruft FingerAlleLos (im alten Stand nur die Tasten)
        if (!ohneLoesung)
        {
            f.FingerAlleLos();
        }
        Assert.Equal(soll, f.StickGehen(1 / 30.0) == (0.0, 0.0));
        Assert.Equal(soll, f.StickZustand.Links is null);
        // ein neuer Daumen (andere Nummer) wird Stick (auch im alten Stand: dort uebernimmt er den haengenden Stick)
        Assert.True(StickGeht(f, 2));
    }

    [Fact]
    public void Eingabemessung_ZeilenNennenVerloreneLoslassenJeGrund()
    {
        var m = new Eingabemessung();
        m.Verloren(Eingabemessung.Grund.Fokus);
        m.Verloren(Eingabemessung.Grund.Verdeckt);
        m.Verloren(Eingabemessung.Grund.Verdeckt);
        m.Knopf(false);
        m.Knopf(true);
        for (var i = 0; i < 10; i++)
        {
            m.Bild(i * 16, true, 0.9, i >= 2, false, 0, false, 0, false);
        }
        var z = m.Zeilen(4);
        Assert.Equal(6, z.Count);
        Assert.Contains("Fokus/Hintergrund 1, Tafel/Laden darueber 2, vom System abgebrochen 0, Nummer neu vergeben 4", z[4], StringComparison.Ordinal);
        Assert.Contains("gedrueckt 1, getippt 1", z[3], StringComparison.Ordinal);
        Assert.StartsWith("  Stick links (gehen)", z[1], StringComparison.Ordinal);
    }

    /// <summary>Jede Zeile des gekuerzten Texts ist eine ganze Zeile des Originals oder der Hinweis am Ende.</summary>
    private static void GanzeZeilen(string original, string gekuerzt, int max)
    {
        Assert.True(Encoding.UTF8.GetByteCount(gekuerzt) <= max);
        var hinweis = string.Format(System.Globalization.CultureInfo.InvariantCulture, BildZeiten.GekuerztZeile, max / 1024);
        var zeilen = gekuerzt.TrimEnd('\n').Split('\n');
        Assert.Equal(hinweis, zeilen[^1]);
        var alle = original.Split('\n').ToHashSet(StringComparer.Ordinal);
        Assert.All(zeilen[..^1].Where(z => z.StartsWith("Kopfzeile", StringComparison.Ordinal)), z => Assert.Contains(z, alle));
        // nicht nur ein Viertel wie bis A 1.67.1 (DateiMax / 4 Zeichen)
        Assert.True(Encoding.UTF8.GetByteCount(gekuerzt) > max * 3 / 4);
    }

    private static string Kopfzeilen(int bytes)
    {
        var sb = new StringBuilder();
        for (var i = 0; sb.Length < bytes; i++)
        {
            sb.Append("Kopfzeile ").Append(i).Append(": Streuung über alle Messungen, Mitte und höchster Wert je Weg").Append('\n');
        }
        return sb.ToString().TrimEnd('\n');
    }

    [Fact]
    public void AnZeilenGekuerzt_NieMittenInDerZeile_MitHinweis()
    {
        var text = Kopfzeilen(40_000);
        GanzeZeilen(text, BildZeiten.AnZeilenGekuerzt(text, 16 * 1024), 16 * 1024);
        // Gegenprobe: die alte Kuerzung endete mitten in einer Zeile
        var alt = text[..(16 * 1024 / 4)];
        Assert.DoesNotContain(alt.Split('\n')[^1], text.Split('\n'));
    }

    [Fact]
    public void Seitenwechsel_UndScrollen_UeberlangerKopf_GanzeZeilen()
    {
        var kopf = Kopfzeilen(30_000);
        var w = new SeitenwechselZeiten { Kopf = kopf };
        GanzeZeilen(kopf, w.Text(), SeitenwechselZeiten.DateiMax);
        var s = new ScrollBildZeiten { Kopf = kopf };
        s.Bild(0, 16, "A", 0, 0, 0, 0);
        GanzeZeilen(kopf, s.Text(), ScrollBildZeiten.DateiMax);
    }

    [Fact]
    public void GodotBericht_GrosserKopfUndEingabe_Passen()
    {
        // fester Kopf so gross wie am Lenovo 23.12.2026 (rund 25 KB, damals Durchsicht-Wege; seit A 1.67.9 Zeitbuch, Eingabe,
        // Monitore): alles steht drin, nichts gekuerzt
        var wege = Kopfzeilen(25_000).Split('\n');
        var log = new GodotBildLog { ZeitbuchZeilen = wege, EingabeZeilen = new Eingabemessung().Zeilen(0) };
        var text = log.Text();
        Assert.True(Encoding.UTF8.GetByteCount(text) <= GodotBildLog.DateiMax);
        Assert.Contains(wege[^1], text, StringComparison.Ordinal);
        Assert.Contains("Nummer neu vergeben 0", text, StringComparison.Ordinal);
        Assert.DoesNotContain("gekürzt", text, StringComparison.Ordinal);
        // Gegenprobe: mit der Grenze der App (16 KB) fehlte das Ende
        Assert.True(Encoding.UTF8.GetByteCount(text) > BildZeiten.DateiMax);
    }

    /// <summary>
    /// A 1.69.1 (Weisung EE-W62i F3 a, Lenovo-Bericht "Stick 365 ms"): die Zeit bis Wirkung zaehlt ab dem Aufsetzen und enthaelt den
    /// Weg des Daumens bis zum Ausschlag 0,3. Der Bericht trennt jetzt den Teil des Programms (ab dem ersten Bild mit Ausschlag).
    /// Daumen 300 ms unterwegs, Wirkung ein Bild nach dem Ausschlag: gesamt 316 ms, Programm 16 ms.
    /// </summary>
    [Fact]
    public void Stick_ZeitBisWirkung_TrenntDaumenwegUndProgramm()
    {
        var m = new Eingabemessung();
        for (var t = 0; t <= 320; t += 4)
        {
            var ausschlag = t < 300 ? 0.2 * t / 300 : 0.9;
            m.Bild(t, true, ausschlag, t >= 316, false, 0, false, 0, false);
        }
        m.Bild(400, false, 0, false, false, 0, false, 0, false);
        var zeile = m.Zeilen(0)[1];
        Assert.Contains("bis Wirkung 316/316/316 ms", zeile, StringComparison.Ordinal);
        Assert.Contains("Programm ab Ausschlag 0.3 16/16/16 ms", zeile, StringComparison.Ordinal);
    }
}
