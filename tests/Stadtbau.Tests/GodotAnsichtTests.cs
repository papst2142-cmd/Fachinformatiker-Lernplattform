using Lernplattform.Core.Spiel;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.82.0 (Weisung P12-959, Werkzeug in Godot Stufe W1 "Ansicht + Speichern"): die Godot-Ansicht oeffnet jedes vorhandene
/// Projekt und jede Fassung und speichert so, dass die Datei bytegleich zur Datei des alten Werkzeugs ist. Geprueft je
/// Testdatei (alle Projekt-Dateien und alle Stadt-Dateien unter <c>Testdaten</c>, dazu Nicos Staedte als Kopie unter
/// <c>Testdaten/nico</c>): einmal der alte Weg (Vorrat waehlt die Basis, <see cref="Projekt.Oeffnen"/>, Speichern von Hand),
/// einmal der Weg der Godot-Ansicht (<see cref="GodotAnsicht.Oeffnen"/>, <see cref="GodotAnsicht.Speichern"/>), je in einem
/// eigenen Datenordner; beide Dateien muessen Byte fuer Byte gleich sein. Gegenprobe: eine Aenderung macht die Datei anders.
/// Mit "Ansicht: bisher" (Vorgabe) bleibt alles wie heute: ohne Eintrag in den Einstellungen und ohne Ansicht-Programm
/// startet das Werkzeug nie die Godot-Ansicht.
/// </summary>
public class GodotAnsichtTests
{
    private const string Ordner = "tests/Stadtbau.Tests/Testdaten/";

    private static readonly Lazy<Spieldatenvorrat> Vorrat = new(() => new Spieldatenvorrat(Daten.Lesen));

    private static IEnumerable<string> Dateien(string endung, string unter = "") =>
        Directory.GetFiles(Path.Combine(Daten.Wurzel, Ordner + unter), "*" + endung).Select(Path.GetFileName).Order(StringComparer.Ordinal)!;

    public static TheoryData<string> Projekte() => [.. Dateien(Projekt.Endung)];

    public static TheoryData<string> Staedte() => [.. Dateien(".fistadt"), .. Dateien(".fistadt", "nico").Select(d => "nico/" + d)];

    /// <summary>Datei in einen frischen Datenordner legen (Projektordner), Pfad zurueck.</summary>
    private static (Werkzeugordner Ablage, string Datei) Ablegen(byte[] inhalt, string name)
    {
        var ablage = Daten.NeueAblage();
        Directory.CreateDirectory(ablage.Projekte);
        var datei = Path.Combine(ablage.Projekte, name + Projekt.Endung);
        File.WriteAllBytes(datei, inhalt);
        return (ablage, datei);
    }

    /// <summary>Alter Weg des Werkzeugs (Hauptansicht.ProjektLaden, dann "Speichern"): Datei danach.</summary>
    private static byte[] AltSpeichern(byte[] inhalt, Action<Projekt>? aendern = null)
    {
        var (ablage, datei) = Ablegen(inhalt, "Projekt");
        var p = Projekt.Oeffnen(datei, Vorrat.Value.FuerProjekt(File.ReadAllBytes(datei)), ablage);
        aendern?.Invoke(p);
        p.Speichern(vonHand: true);
        return File.ReadAllBytes(datei);
    }

    /// <summary>Weg der Godot-Ansicht (Oeffnen und Speichern ueber <see cref="GodotAnsicht"/>): Datei danach.</summary>
    private static byte[] GodotSpeichern(byte[] inhalt)
    {
        var (ablage, datei) = Ablegen(inhalt, "Projekt");
        var p = GodotAnsicht.Oeffnen(datei, Vorrat.Value, ablage);
        GodotAnsicht.Speichern(p);
        return File.ReadAllBytes(datei);
    }

    /// <summary>Projekt-Datei aus einer Stadt-Datei, wie das alte Werkzeug sie beim Einlesen anlegt.</summary>
    private static byte[] ProjektAusStadt(string stadt)
    {
        var daten = Daten.Lesen(Ordner + stadt) ?? throw new FileNotFoundException(stadt);
        var p = Projekt.AusStadtDatei(daten, Vorrat.Value.FuerStadtDatei(daten), Daten.NeueAblage(), "Aus Stadt");
        p.Speichern(vonHand: true);
        return File.ReadAllBytes(p.Datei);
    }

    [Theory]
    [MemberData(nameof(Projekte))]
    public void Projekt_GodotSpeichert_BytegleichZumAltenWerkzeug(string datei)
    {
        var inhalt = Daten.Lesen(Ordner + datei) ?? throw new FileNotFoundException(datei);
        var alt = AltSpeichern(inhalt);
        Assert.Equal(alt, GodotSpeichern(inhalt));
    }

    [Theory]
    [MemberData(nameof(Staedte))]
    public void Stadt_GodotSpeichert_BytegleichZumAltenWerkzeug(string datei)
    {
        var inhalt = ProjektAusStadt(datei);
        var alt = AltSpeichern(inhalt);
        Assert.Equal(alt, GodotSpeichern(inhalt));
        // die Ansicht zeigt genau die Stadt des Projekts
        var (ablage, pfad) = Ablegen(inhalt, "Zeigen");
        var g = GodotAnsicht.Oeffnen(pfad, Vorrat.Value, ablage);
        Assert.Equal(g.Stand().Schreiben(), GodotAnsicht.Stadt(g).Schreiben());
    }

    [Fact]
    public void Gegenprobe_Aenderung_MachtDateiAnders()
    {
        var inhalt = ProjektAusStadt("nico/stadt1_S0.53.1.fistadt");
        var alt = AltSpeichern(inhalt, p => p.AussenAendern("Laterne 20", Daten.Laterne20Frei));
        Assert.NotEqual(alt, GodotSpeichern(inhalt));
    }

    [Fact]
    public void Fassungen_AlleVorhanden_UndGleichDemSpiel()
    {
        var liste = GodotAnsicht.Fassungen(Daten.Lesen);
        var aktiv = AktiveFassung.AktiveNummer(Daten.Lesen);
        Assert.Equal(Enumerable.Range(0, checked((int)aktiv + 1)).Select(n => (long)n), liste);
        foreach (var n in liste)
        {
            Assert.Equal(AktiveFassung.LadenNummer(Daten.Lesen, n).Schreiben(), GodotAnsicht.Fassung(Daten.Lesen, n).Schreiben());
        }
    }

    [Fact]
    public void Ansicht_VorgabeBisher_UndUmschalten()
    {
        var o = Daten.NeueAblage();
        Assert.False(WerkzeugEinstellungen.AnsichtGodot(o));
        Assert.False(GodotAnsicht.StattBisher(o));
        WerkzeugEinstellungen.AnsichtGodotSetzen(o, true);
        Assert.True(WerkzeugEinstellungen.AnsichtGodot(o));
        Assert.False(GodotAnsicht.StattBisher(o));   // ohne Ansicht-Programm (Starter) bleibt es beim bisherigen Weg
        Assert.Contains("\"ansicht\"", File.ReadAllText(WerkzeugEinstellungen.Datei(o)), StringComparison.Ordinal);
        WerkzeugEinstellungen.AnsichtGodotSetzen(o, false);
        Assert.False(WerkzeugEinstellungen.AnsichtGodot(o));
        Assert.DoesNotContain("\"ansicht\"", File.ReadAllText(WerkzeugEinstellungen.Datei(o)), StringComparison.Ordinal);
    }

    [Fact]
    public void Argumente_NennenDatenordnerUndProjekt()
    {
        var o = Daten.NeueAblage();
        string[] vorgabe = ["--uhr", "tag", "--jahreszeit", "sommer", "--fest", "kein", "--skalierung", "1"];
        Assert.Equal(["--", "--daten", o.Wurzel, .. vorgabe], GodotAnsicht.Argumente(o, null));
        Assert.Equal(["--", "--daten", o.Wurzel, "--projekt", "a.fisbau", .. vorgabe], GodotAnsicht.Argumente(o, "a.fisbau"));
    }

    /// <summary>Weisung P12-964 G1/G3: die Vorschau des bisherigen Werkzeugs (Tag/Nacht, Jahreszeit, Fest) und seine Skalierung gehen
    /// mit; das Godot-Werkzeug liest dieselben Werte zurueck (jede Jahreszeit, jedes Fest), unbekannte Werte sind ein Fehler.</summary>
    [Fact]
    public void Argumente_VorschauUndSkalierung_HinUndZurueck()
    {
        var o = Daten.NeueAblage();
        var a = GodotAnsicht.Argumente(o, null, new Ansicht3D.Einstellung(true, Jahreszeit.Winter, Festzeit.Halloween), 1.5);
        Assert.Equal(["--", "--daten", o.Wurzel, "--uhr", "nacht", "--jahreszeit", "winter", "--fest", "halloween", "--skalierung", "1.5"], a);
        foreach (var (_, j) in GodotAnsicht.Jahreszeiten)
        {
            var w = GodotAnsicht.Argumente(o, null, new Ansicht3D.Einstellung(false, j, null));
            Assert.Equal(j, GodotAnsicht.JahreszeitAus(w[w.IndexOf("--jahreszeit") + 1]));
        }
        foreach (var (_, f) in GodotAnsicht.Feste)
        {
            var w = GodotAnsicht.Argumente(o, null, new Ansicht3D.Einstellung(false, Jahreszeit.Sommer, f));
            Assert.Equal(f, GodotAnsicht.FestAus(w[w.IndexOf("--fest") + 1]));
        }
        Assert.Equal(4, GodotAnsicht.Jahreszeiten.Count);
        Assert.Equal(Jahreszeit.Sommer, GodotAnsicht.JahreszeitAus(null));
        Assert.Null(GodotAnsicht.FestAus(null));
        Assert.Throws<ArgumentException>(() => GodotAnsicht.JahreszeitAus("sommmer"));
        Assert.Throws<ArgumentException>(() => GodotAnsicht.FestAus("karneval"));
        Assert.Equal("4", GodotAnsicht.Argumente(o, null, null, 9)[^1]);
    }
}
