using System.Text.RegularExpressions;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;
using Xunit;
using static Lernplattform.Core.Spiel.SpielDaten;

namespace Stadtbau.Tests;

/// <summary>
/// S 0.83.0 (Weisung P12-995 Schritt 0, WG-08 Frage 2 = a): der Ablauf beim Bauen steht ohne Oberflaeche in Stadtbau.Core
/// (<see cref="AussenAblauf"/>, <see cref="InnenAblauf"/>, <see cref="EntwurfAblauf"/>). Je verschobenem Schritt: der Schritt ueber
/// den Ablauf ergibt dieselbe Stadt (bytegleich, sortiertes JSON) wie der Aufruf, den die Avalonia-Flaeche vorher selbst machte;
/// Gegenprobe je Schritt: ein anderer Wert ergibt eine andere Stadt (der Vergleich sieht Unterschiede). Dazu der Waechter, dass die
/// Oberflaeche keine Schritte mehr selbst macht (mit Gegenprobe).
/// </summary>
public class AblaufTests
{
    private static Spieldaten D => Daten.Spiel;

    private static Projekt Leer(string name = "Ablauf") => Projekt.Neu(name, D, Daten.NeueAblage(), null, (40, 30));

    private static string Text(Projekt p) => PythonJson.Text(p.AussenStand, sortiert: true);

    private static string Innen(Projekt p, string ort) => PythonJson.Text(p.Grundriss(ort), sortiert: true);

    /// <summary>Ablauf und direkter Aufruf auf zwei gleichen Projekten, Gegenprobe auf einem dritten mit anderem Wert.</summary>
    private static void Gleich(Action<AussenAblauf> ablauf, Action<Projekt> direkt, Action<Projekt> anders, Action<Projekt>? vorher = null)
    {
        var a = Leer();
        var b = Leer();
        var c = Leer();
        foreach (var p in new[] { a, b, c })
        {
            vorher?.Invoke(p);
        }
        var abl = new AussenAblauf();
        abl.Zeigen(a);
        ablauf(abl);
        direkt(b);
        anders(c);
        Assert.Equal(Text(b), Text(a));
        Assert.NotEqual(Text(c), Text(a));
    }

    private static void Baum(Projekt p) => p.AussenAendern("Baum", a => AussenBearbeitung.Setzen(a, AussenArt.Baum, 10, 10));

    private static AussenStelle ErsterBaum(Projekt p) =>
        AussenBearbeitung.Alle(p.AussenStand).First(z => z.Stelle.Art == AussenArt.Baum).Stelle;

    [Fact]
    public void Setzen_GleichDemAltenWeg()
    {
        Gleich(
            l =>
            {
                l.SetzenArt = AussenArt.Baum;
                Assert.NotNull(l.SetzenAn(12.2, 8.1));
                Assert.Null(l.SetzenArt);
            },
            p => p.AussenAendern("Setzen", a => AussenBearbeitung.SetzenUndDrehen(a, AussenArt.Baum, 12.2, 8.1, true, null, 0)),
            p => p.AussenAendern("Setzen", a => AussenBearbeitung.SetzenUndDrehen(a, AussenArt.Baum, 12.2, 8.1, false, null, 0)));
    }

    [Fact]
    public void SetzenGedreht_GleichDemAltenWeg()
    {
        Gleich(
            l =>
            {
                l.SetzenArt = AussenArt.Strasse;
                l.SetzenDrehen();
                l.SetzenAn(20, 12);
            },
            p => p.AussenAendern("Setzen", a => AussenBearbeitung.SetzenUndDrehen(a, AussenArt.Strasse, 20, 12, true, null, 1)),
            p => p.AussenAendern("Setzen", a => AussenBearbeitung.SetzenUndDrehen(a, AussenArt.Strasse, 20, 12, true, null, 0)));
    }

    [Fact]
    public void Verschieben_GleichDemAltenWeg()
    {
        Gleich(
            l =>
            {
                l.Waehlen(ErsterBaum(l.Projekt!));
                l.Verschieben(2, 1);
            },
            p => p.AussenAendern("Verschieben", a => AussenBearbeitung.Verschieben(a, ErsterBaum(p), 2, 1, true)),
            p => p.AussenAendern("Verschieben", a => AussenBearbeitung.Verschieben(a, ErsterBaum(p), 1, 2, true)),
            Baum);
    }

    [Fact]
    public void KopierenUndLoeschen_GleichDemAltenWeg()
    {
        Gleich(
            l =>
            {
                l.Waehlen(ErsterBaum(l.Projekt!));
                l.Kopieren();
            },
            p => p.AussenAendern("Kopie", a => AussenBearbeitung.Kopieren(a, ErsterBaum(p))),
            _ => { },
            Baum);
        Gleich(
            l =>
            {
                l.Waehlen(ErsterBaum(l.Projekt!));
                l.Loeschen();
                Assert.Null(l.Auswahl);
            },
            p => p.AussenAendern("Löschen", a => AussenBearbeitung.Loeschen(a, ErsterBaum(p))),
            _ => { },
            Baum);
    }

    [Fact]
    public void Drehen_GleichDemAltenWeg()
    {
        void Strasse(Projekt p) => p.AussenAendern("Straße", a => AussenBearbeitung.Setzen(a, AussenArt.Strasse, 12, 8));
        AussenStelle S(Projekt p) => AussenBearbeitung.Alle(p.AussenStand).First(z => z.Stelle.Art == AussenArt.Strasse).Stelle;
        Gleich(
            l =>
            {
                l.Waehlen(S(l.Projekt!));
                l.DrehenUm(30);
            },
            p => p.AussenAendern("Drehen", a => AussenBearbeitung.Drehen(a, S(p), 30)),
            p => p.AussenAendern("Drehen", a => AussenBearbeitung.Drehen(a, S(p), 45)),
            Strasse);
    }

    [Fact]
    public void Ziehen_GleichDemAltenWeg()
    {
        Gleich(
            l =>
            {
                l.SetzenArt = AussenArt.Ziehen;
                l.SetzenModell = AussenBearbeitung.ZiehKennungStrasse;
                l.ZiehAnfangSetzen(4, 4);
                Assert.NotNull(l.ZiehenBis(14, 4));
                Assert.Null(l.ZiehAnfang);
            },
            p => p.AussenAendern("x", a => AussenBearbeitung.Ziehen(a, ZiehArt.Strasse, 4, 4, 14, 4, true, out _)),
            p => p.AussenAendern("x", a => AussenBearbeitung.Ziehen(a, ZiehArt.Strasse, 4, 4, 16, 4, true, out _)));
    }

    [Fact]
    public void GruppeVerschieben_GleichDemAltenWeg()
    {
        void Zwei(Projekt p)
        {
            Baum(p);
            p.AussenAendern("Baum", a => AussenBearbeitung.Setzen(a, AussenArt.Baum, 16, 12));
        }
        List<AussenStelle> Alle(Projekt p) => [.. AussenBearbeitung.Alle(p.AussenStand).Where(z => z.Stelle.Art == AussenArt.Baum).Select(z => AussenBearbeitung.Ganz(z.Stelle))];
        Gleich(
            l =>
            {
                l.GruppeSetzen(Alle(l.Projekt!));
                Assert.True(l.GruppeAktiv);
                l.Verschieben(1, 1);
                Assert.True(l.GruppeAktiv);
            },
            p =>
            {
                var g = Alle(p);
                p.AussenAendern(Texte.GruppeVerschoben, a => AussenBearbeitung.Verschieben(a, g, 1, 1, true));
            },
            p =>
            {
                var g = Alle(p).Take(1).ToList();
                p.AussenAendern(Texte.GruppeVerschoben, a => AussenBearbeitung.Verschieben(a, g, 1, 1, true));
            },
            Zwei);
    }

    [Fact]
    public void NurLesen_KeinSchritt()
    {
        var p = Leer();
        var vorher = Text(p);
        var l = new AussenAblauf();
        l.Zeigen(null);
        l.SetzenArt = AussenArt.Baum;
        Assert.Null(l.SetzenAn(5, 5));
        l.Zeigen(p);
        l.SetzenArt = AussenArt.Baum;
        Assert.NotNull(l.SetzenAn(5, 5));
        Assert.NotEqual(vorher, Text(p));
    }

    [Fact]
    public void SetzenBeendetMassbandUndAndere()
    {
        var l = new AussenAblauf();
        l.Zeigen(Leer());
        var andere = 0;
        l.AndereEnden += () => andere++;
        l.MassbandAn = true;
        l.SetzenArt = AussenArt.Baum;
        Assert.False(l.MassbandAn);
        Assert.True(andere >= 1);
    }

    // ---- Innenraum ------------------------------------------------------------------------------------------------------------

    private static Projekt Markt() => Projekt.Neu("Ablauf innen", D, Daten.NeueAblage(), "elektromarkt");

    /// <summary>S 0.84.0 (Weisung GU-45o Punkt 4): die Tasten im Innenraum wirken im 3D-Fenster (Godot-Namen) wie im Grundriss.</summary>
    [Fact]
    public void Innen_Tasten_WirkenImGrundrissUndImFenster()
    {
        const string ort = "elektromarkt";
        var (a, b) = (Markt(), Markt());
        var (l, soll) = (new InnenAblauf(), new InnenAblauf());
        l.Zeigen(a, ort);
        soll.Zeigen(b, ort);
        bool Taste(string godot, bool strg = false, bool umschalt = false) => l.Taste(AussenAblauf.TasteAusGodot(godot), strg, umschalt);
        Assert.False(Taste("Right"), "ohne Auswahl wirkt keine Taste");
        l.SetzenTyp = soll.SetzenTyp = "pflanze";
        l.Waehlen(l.SetzenAn(3.33, 2.21));
        soll.Waehlen(soll.SetzenAn(3.33, 2.21));
        var stand = Innen(a, ort);
        Assert.False(Taste("Back"), "die Zurueck-Taste von Android loescht nichts (Lauf 1714)");
        Assert.Equal(stand, Innen(a, ort));
        foreach (var (taste, strg, schritt) in new (string, bool, Action)[]
                 {
                     ("Right", false, () => soll.VerschiebenStill(Bearbeitung.Raster, 0)), ("Down", false, () => soll.VerschiebenStill(0, Bearbeitung.Raster)),
                     ("Left", false, () => soll.VerschiebenStill(-Bearbeitung.Raster, 0)), ("Up", false, () => soll.VerschiebenStill(0, -Bearbeitung.Raster)),
                     ("R", false, soll.Drehen), ("D", true, soll.Kopieren), ("Backspace", false, soll.Loeschen),
                 })
        {
            var vorher = Innen(a, ort);
            Assert.True(Taste(taste, strg), taste);
            schritt();
            Assert.Equal(Innen(b, ort), Innen(a, ort));
            Assert.True(vorher != Innen(a, ort), taste + " aendert nichts");
        }
        Assert.False(Taste("D"), "D ohne Strg ist keine Taste");
        // das Godot-Fenster gibt jede uebrige Taste hierher, Rueckgaengig, Wiederholen und Speichern wie draussen
        // (im Hauptfenster macht sie das Hauptfenster selbst: _teil gesetzt)
        var fenster = File.ReadAllText(Path.Combine(Daten.Wurzel, "src", "Stadtbau.Godot", "src", "Ansicht.Innen.cs"));
        Assert.Contains("return g.Taste(taste, strg, umschalt);", fenster, StringComparison.Ordinal);
        Assert.Contains("InnenTaste(AussenAblauf.TasteAusGodot(t.Keycode.ToString()), t.CtrlPressed || t.MetaPressed, t.ShiftPressed);", fenster, StringComparison.Ordinal);
        Assert.Contains("case \"Z\" or \"Y\" or \"S\" when strg && _teil is null:", fenster, StringComparison.Ordinal);
    }

    [Fact]
    public void Innen_SetzenVerschiebenDrehenKopierenLoeschen_GleichDemAltenWeg()
    {
        const string ort = "elektromarkt";
        var a = Markt();
        var b = Markt();
        var c = Markt();
        var l = new InnenAblauf();
        Assert.True(l.Zeigen(a, ort));
        Assert.False(l.Zeigen(a, ort));
        l.SetzenTyp = "pflanze";
        var s = l.SetzenAn(3.33, 2.21);
        Assert.NotNull(s);
        var t = b.Aendern(ort, "Setzen", g => Bearbeitung.Setzen(g, "pflanze", 3.33, 2.21, true));
        c.Aendern(ort, "Setzen", g => Bearbeitung.Setzen(g, "pflanze", 3.33, 2.21, false));
        Assert.Equal(Innen(b, ort), Innen(a, ort));
        Assert.NotEqual(Innen(c, ort), Innen(a, ort));
        s = l.VerschiebenUm(1, 0.5);
        t = b.Aendern(ort, "Verschieben", g => Bearbeitung.Verschieben(g, t!, 1, 0.5, true));
        Assert.Equal(Innen(b, ort), Innen(a, ort));
        l.Drehen();
        b.Aendern(ort, "Drehen", g => Bearbeitung.Drehen(g, t!));
        Assert.Equal(Innen(b, ort), Innen(a, ort));
        l.Kopieren();
        b.Aendern(ort, "Kopie", g => Bearbeitung.Kopieren(g, t!));
        Assert.Equal(Innen(b, ort), Innen(a, ort));
        l.Loeschen();
        Assert.Null(l.Auswahl);
        Assert.NotEqual(Innen(b, ort), Innen(a, ort));
    }

    // ---- Entwurf --------------------------------------------------------------------------------------------------------------

    private const string Tuer = Bauteile.Praefix + "building-door";

    [Fact]
    public void Entwurf_SetzenKopierenLoeschen_GleichDemAltenWeg()
    {
        var a = new EntwurfAblauf(new Entwurf());
        var b = new Entwurf();
        a.TeilSetzen(Tuer);
        a.SetzenDrehen();
        var i = a.SetzenAn(0, 0);
        Assert.True(i >= 0);
        Assert.Equal(i, a.Auswahl);
        Assert.True(a.Ungespeichert);
        var j = b.Setzen(Tuer, 0, 0, 0, 1);
        Assert.Equal(PythonJson.Text(b.Daten(), true), PythonJson.Text(a.Entwurf.Daten(), true));
        // Gegenprobe: ohne Drehung ist es ein anderer Entwurf
        var c = new Entwurf();
        c.Setzen(Tuer, 0, 0, 0, 0);
        Assert.NotEqual(PythonJson.Text(c.Daten(), true), PythonJson.Text(a.Entwurf.Daten(), true));
        a.Kopieren(i);
        b.Kopieren(j);
        Assert.Equal(PythonJson.Text(b.Daten(), true), PythonJson.Text(a.Entwurf.Daten(), true));
        a.Loeschen(a.Auswahl);
        Assert.Equal(-1, a.Auswahl);
        a.Gespeichert();
        Assert.False(a.Ungespeichert);
    }

    // ---- Waechter: die Oberflaeche macht keine Schritte mehr selbst -------------------------------------------------------------

    /// <summary>Aufrufe, die einen Schritt in den Verlauf schreiben; sie stehen nur noch im Ablauf (Stadtbau.Core).</summary>
    internal static readonly Regex Schritt = new(@"_projekt\.(AussenAendern|EtagenAendern)\(|_projekt\.Aendern\(_ort|\bEntwurf\.(Setzen|Drehen|Kopieren|Loeschen|Verschieben|EbeneWechseln|EingangFestlegen)\(", RegexOptions.Compiled);

    /// <summary>Dateien der Flaechen, deren Ablauf nach Core gezogen ist (nur diese; die uebrigen Karten-Teile folgen mit W3).</summary>
    internal static readonly string[] Flaechen =
    [
        "KartenFlaeche.cs", "KartenFlaeche.Mehrfach.cs", "KartenFlaeche.Reihe.cs", "KartenFlaeche.Tuer.cs", "KartenFlaeche.Gelaende.cs",
        "KartenFlaeche.Strassenzug.cs", "KartenFlaeche.Werkzeuge.cs", "GrundrissFlaeche.cs",
    ];

    /// <summary>Alle Quellen des 3D-Fensters (Godot) ohne die Proben: seit S 0.84.0 die einzige 3D-Ansicht, sie loest die alten Ebenen
    /// (<c>DreiBedienung</c>, <c>EntwurfBedienung</c>, <c>InnenDreiBedienung</c>) in diesen Waechtern ab.</summary>
    internal static List<string> GodotQuellen()
    {
        var alle = Directory.GetFiles(Path.Combine(Daten.Wurzel, "src", "Stadtbau.Godot", "src"), "*.cs").Where(d => !d.EndsWith("probe.cs", StringComparison.Ordinal)).Order(StringComparer.Ordinal).ToList();
        foreach (var f in new[] { "Ansicht.Bauen.cs", "Ansicht.Entwurf.cs", "Ansicht.Innen.cs" })
        {
            Assert.Contains(alle, d => Path.GetFileName(d) == f);
        }
        return alle;
    }

    [Fact]
    public void Oberflaeche_MachtKeineSchritteSelbst()
    {
        var ordner = Path.Combine(Daten.Wurzel, "src", "Stadtbau.Flaeche", "Oberflaeche");
        foreach (var f in Flaechen.Select(f => Path.Combine(ordner, f)).Concat(GodotQuellen()))
        {
            var zeilen = File.ReadAllLines(f).Where(z => !z.TrimStart().StartsWith("//", StringComparison.Ordinal));
            Assert.Empty(zeilen.Where(z => Schritt.IsMatch(z)).Select(z => Path.GetFileName(f) + ": " + z.Trim()));
        }
        // Gegenprobe: genau die Zeilen, die vorher in den Flaechen standen, erkennt der Waechter
        Assert.Matches(Schritt, "        var neu = _projekt.AussenAendern(\"Setzen\", a => x);");
        Assert.Matches(Schritt, "        _projekt.Aendern(_ort, \"Drehen\", g => Bearbeitung.Drehen(g, a));");
        Assert.Matches(Schritt, "                Entwurf.Loeschen(Auswahl);");
        Assert.DoesNotMatch(Schritt, "        Ablauf.Loeschen(Auswahl);");
    }
}
