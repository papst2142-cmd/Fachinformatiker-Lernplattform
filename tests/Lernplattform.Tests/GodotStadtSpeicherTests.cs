using System.Reflection;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2 (Weisung GP-59 Antwort 3a): die fertig gerechnete Stadt wird im Datenordner zwischengespeichert und beim naechsten
/// Start nur gelesen. Prueft Nicos Ziel "schneller Start, aber nie eine falsche Stadt": alles kommt gleich zurueck, eine Datei mit
/// anderem Schluessel (anderer Programmstand, andere Eingaben) oder ein einziges kaputtes Byte wird nie benutzt, alte Staende werden
/// ersetzt, und kommt in <see cref="Stadtdaten"/> ein neues Feld dazu, wird der Test rot, bis der Speicher es mitschreibt.
/// </summary>
public sealed class GodotStadtSpeicherTests
{
    /// <summary>Wie StadtRechnen.Rechner im Godot-Spiel (Engine, Spiel-Kern).</summary>
    private static readonly Type[] Rechner = [typeof(Lernplattform.Core.Spiel.Probe.StadtSzene), typeof(Lernplattform.Core.Spiel.Stadt)];

    private static Stadtdaten Probe()
    {
        var d = new Stadtdaten
        {
            Format = 2, Titel = "Stadt 1, Fassung 5", Abgesenkt = "Laternen 74/74", Tuerwege = "Tueren 12, mit Fehler 0, Pflasterstuecke am Boden 0", Tuerplatten = "Tueren 12, mit Platte 11, deckt Fenster 0", WegeStoss = "Stossstellen 40, mit Strich 0", Modelle = "im Band 5, geschnitten 0", Bodenflicken = "Stadtteile 3, Loch 12,50 m2, Flicken 12,50 m2", Parks = "Parks 12, Flaechenstuecke 48, ueber dem Boden 0, Seiten 0", Nah = 24, NahWeg = 28, Breite = 120.5f, Tiefe = 80.25f,
            Meter = 1.5f, Schritt = 0.25, Spalten = 3, Zeilen = 2, StartX = 1.5f, StartZ = 2.5f, LadenMs = 1, BauenMs = 2, GesamtMs = 3, SchereMs = 4,
            Frei = [0b101, 0xFF], Boden = [0f, 0.1f, 0.2f, 0.3f, 0.4f, -0.5f], LichtRg = [1, 2, 3, 4], LichtBreite = 2, LichtHoehe = 1,
            LichtX = -3, LichtZ = 4, LichtZelle = 0.5f,
        };
        d.Netze.Add(new Stadtdaten.NetzDaten("boden", 10, [1, 2, 3, 4, 5, 6, 7, 8, 9], [0, 0, 0], true));
        d.Netze.Add(new Stadtdaten.NetzDaten("haus", 1, [], [], false));
        d.Saetze.Add(new Stadtdaten.Satz(1, 1, 2, 3, 4, 5, 6, [1, 0, 0, 0, 0, 1, 0, 0, 0, 0, 1, 0, 7, 8, 9, 1]));
        d.SatzGruen.Add(true);
        d.Kacheln.Add(new Stadtdaten.Kachel(1, 2, 0, 0, 10, 10, 5, 0, 5, 7, 0, 1, 0, -1, [1], []));
        d.Lampen.Add((1, 2, 3));
        d.Tageslicht.Add([1, 2, 3, 4, 5, 6, 7, 8]);
        return d;
    }

    private static string Text(Stadtdaten d) => System.Text.Json.JsonSerializer.Serialize(new
    {
        d.Format, d.Titel, d.Abgesenkt, d.Tuerwege, d.Tuerplatten, d.WegeStoss, d.Modelle, d.Bodenflicken, d.Parks, d.Nah, d.NahWeg, d.Breite, d.Tiefe, d.Meter, d.Schritt, d.Spalten, d.Zeilen, d.StartX, d.StartZ,
        d.LadenMs, d.BauenMs, d.GesamtMs, d.SchereMs, d.Frei, d.Boden, d.LichtRg, d.LichtBreite, d.LichtHoehe, d.LichtX, d.LichtZ, d.LichtZelle,
        Netze = d.Netze.Select(n => new { n.Name, n.Art, n.Ecken, n.Indizes, n.PruefsummeGleich }),
        Saetze = d.Saetze.Select(s => new { s.Netz, s.TanneAn, s.TanneSaat, s.TanneB, s.TanneH, s.TanneFuss, s.LaubH, s.Lagen }),
        d.SatzGruen,
        Kacheln = d.Kacheln.Select(k => new { k.Spalte, k.Reihe, k.MinX, k.MinZ, k.MaxX, k.MaxZ, k.KugelX, k.KugelY, k.KugelZ, k.Halb, k.FernStart, k.FernAnzahl, k.FestMit, k.FestOhne, k.HausMit, k.HausOhne }),
        Lampen = d.Lampen.Select(l => new[] { l.X, l.Y, l.Z }),
        d.Tageslicht,
    });

    [Fact]
    public void Schreiben_Lesen_AllesGleich_AltesErsetzt()
    {
        using var ordner = new TempOrdner();
        var d = Probe();
        StadtSpeicher.Schreiben(ordner.Pfad, "alt", d);
        var schluessel = StadtSpeicher.Schluessel(Rechner, "schere=True", "stellen=True");
        StadtSpeicher.Schreiben(ordner.Pfad, schluessel, d);
        Assert.Equal(Text(d), Text(StadtSpeicher.Lesen(ordner.Pfad, schluessel)!));
        Assert.Single(Directory.EnumerateFiles(ordner.Pfad, StadtSpeicher.Vorsatz + "*"));
        Assert.Null(StadtSpeicher.Lesen(ordner.Pfad, "alt"));
    }

    /// <summary>Umstieg Godot (GU-02, L2): die Stadt des neuen Spielstands und die mit den Orten des Spielers bleiben nebeneinander
    /// liegen; die zuletzt gezeigte gilt nur zum selben Grund-Schluessel (neuer Programmstand = neu rechnen).</summary>
    [Fact]
    public void Behalten_UndZuletzt()
    {
        using var ordner = new TempOrdner();
        var d = Probe();
        StadtSpeicher.Schreiben(ordner.Pfad, "grund", d);
        StadtSpeicher.Schreiben(ordner.Pfad, "orte", d, "grund");
        Assert.NotNull(StadtSpeicher.Lesen(ordner.Pfad, "grund"));
        Assert.NotNull(StadtSpeicher.Lesen(ordner.Pfad, "orte"));
        StadtSpeicher.Schreiben(ordner.Pfad, "neu", d);
        Assert.Single(Directory.EnumerateFiles(ordner.Pfad, StadtSpeicher.Vorsatz + "*.bin"));
        Assert.Null(StadtSpeicher.ZuletztLesen(ordner.Pfad, "grund"));
        StadtSpeicher.ZuletztSchreiben(ordner.Pfad, "grund", "orte", "abc");
        Assert.Equal(("orte", "abc"), StadtSpeicher.ZuletztLesen(ordner.Pfad, "grund"));
        Assert.Null(StadtSpeicher.ZuletztLesen(ordner.Pfad, "anders"));
    }

    [Fact]
    public void AndererSchluessel_KaputteDatei_FehlendeDatei_NieBenutzt()
    {
        using var ordner = new TempOrdner();
        var s = StadtSpeicher.Schluessel(Rechner, "a");
        Assert.NotEqual(s, StadtSpeicher.Schluessel(Rechner, "b"));
        Assert.Null(StadtSpeicher.Lesen(ordner.Pfad, s));
        StadtSpeicher.Schreiben(ordner.Pfad, s, Probe());
        var datei = StadtSpeicher.Datei(ordner.Pfad, s);
        // eine fremde Datei unter dem richtigen Namen (Schluessel im Kopf anders)
        File.Copy(datei, StadtSpeicher.Datei(ordner.Pfad, "zzzz"));
        Assert.Null(StadtSpeicher.Lesen(ordner.Pfad, "zzzz"));
        var bytes = File.ReadAllBytes(datei);
        for (var i = 0; i < bytes.Length; i += Math.Max(1, bytes.Length / 40))
        {
            var kaputt = (byte[])bytes.Clone();
            kaputt[i] ^= 0x10;
            File.WriteAllBytes(datei, kaputt);
            Assert.Null(StadtSpeicher.Lesen(ordner.Pfad, s));
        }
        File.WriteAllBytes(datei, bytes[..^1]);
        Assert.Null(StadtSpeicher.Lesen(ordner.Pfad, s));
        File.WriteAllBytes(datei, [.. bytes, 0]);
        Assert.Null(StadtSpeicher.Lesen(ordner.Pfad, s));
        File.WriteAllBytes(datei, bytes);
        Assert.NotNull(StadtSpeicher.Lesen(ordner.Pfad, s));
    }

    /// <summary>Waechter: jedes Feld von <see cref="Stadtdaten"/> steht in dieser Liste und damit im Speicher (sonst fehlte es nach
    /// dem Lesen still).</summary>
    [Fact]
    public void JedesFeldWirdGespeichert()
    {
        string[] gespeichert = ["Format", "Kacheln", "SatzGruen", "Nah", "NahWeg", "Titel", "Breite", "Tiefe", "Meter", "Netze", "Saetze", "Lampen",
            "LichtRg", "LichtBreite", "LichtHoehe", "LichtX", "LichtZ", "LichtZelle", "Schritt", "Spalten", "Zeilen", "Frei", "Boden", "StartX",
            "StartZ", "Tageslicht", "LadenMs", "BauenMs", "GesamtMs", "SchereMs", "Abgesenkt", "Tuerwege", "Tuerplatten", "WegeStoss", "Modelle", "Bodenflicken", "Parks", "Teilbau"];
        var felder = typeof(Stadtdaten).GetFields(BindingFlags.Public | BindingFlags.Instance).Select(f => f.Name).Order(StringComparer.Ordinal);
        Assert.Equal(gespeichert.Order(StringComparer.Ordinal), felder);
        Assert.DoesNotContain(typeof(Stadtdaten).GetProperties(BindingFlags.Public | BindingFlags.Instance), p => p.CanWrite);
    }
}
