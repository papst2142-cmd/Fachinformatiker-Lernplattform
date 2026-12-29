using System.Text.Json.Nodes;
using Lernplattform.Core.Design;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;
using Lernplattform.Spiel.Godot;

namespace Lernplattform.Tests;

/// <summary>
/// Eine Engine U5 A1 (Weisung GU-45cg, Plan GU-109): die Stadt laeuft in der einen App im selben Prozess. Die Uebergabe im
/// Speicher muss gleich der sein, die die App heute in uebergabe.json schreibt (sonst spielte die Stadt anders), und eine Runde
/// gibt ihre Rueckgabe genau einmal an den Lern-Start zurueck.
/// </summary>
public sealed class StadtImProzessTests
{
    private static JsonObject Einstellungen(Grafikstufe stufe)
    {
        var o = new JsonObject();
        Grafikstufen.Wert(o, stufe);
        if (stufe == Grafikstufe.Eigene)
        {
            Grafikstufen.EigeneWert(o, new Grafikwerte(Grafikstufen.FernAbNiedrig, Grafikstufen.GruenBisHoch, true, Grafikstufen.AufloesungNiedrig, 60));
        }
        return o;
    }

    [Theory]
    [InlineData(Grafikstufe.Niedrig, false)]
    [InlineData(Grafikstufe.Mittel, true)]
    [InlineData(Grafikstufe.Hoch, false)]
    [InlineData(Grafikstufe.Eigene, true)]
    public void Uebergabe_GleichDerApp(Grafikstufe stufe, bool handy)
    {
        var werte = Einstellungen(stufe);
        var app = GodotStart.UebergabeFuer(werte, handy, "1.67.9");
        var eine = StadtImProzess.UebergabeFuer(werte, handy, "1.67.9", new Dictionary<string, string>());
        // gleiche Datei, die die App schreibt (Stufe, Datum, Geraet, Version, eigene Werte)
        Assert.Equal(app.Json(), eine.Json());
    }

    [Fact]
    public void Uebergabe_OhneEinstellungen_WieDieAppOhneDatei()
    {
        Assert.Equal(GodotStart.UebergabeFuer([], false, "1.67.9").Json(), StadtImProzess.UebergabeFuer(null, false, "1.67.9", new Dictionary<string, string>()).Json());
    }

    [Fact]
    public void Uebergabe_RingfarbenAusDerFarbwelt()
    {
        var p = Farbwelt.Berechne(Farbwelt.Dunkel, Farbwelt.StandardGrundfarbe, Farbwelt.StandardHintergrund);
        var u = StadtImProzess.UebergabeFuer(null, false, "1.67.9", p.Farben);
        Assert.Equal(p.Farben["accent"], u.RingA, ignoreCase: true);
        Assert.Equal(p.Farben["accent2"], u.RingB, ignoreCase: true);
        Assert.Equal(p.Farben["ring_bg"], u.RingGrund, ignoreCase: true);
        // ungueltige Farbe bleibt leer (wie Uebergabe.Farbe in der App)
        Assert.Equal("", StadtImProzess.UebergabeFuer(null, false, "1.67.9", new Dictionary<string, string> { ["accent"] = "rot" }).RingA);
    }

    [Fact]
    public void Runde_GibtRueckgabeGenauEinmal_UndZweiteRundeGeht()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "stadt_im_prozess_" + Guid.NewGuid().ToString("N"));
        try
        {
            var u = StadtImProzess.UebergabeFuer(null, false, "1.67.9", new Dictionary<string, string>());
            var erhalten = new List<Rueckgabe?>();
            var vorher = StadtImProzess.Runden;
            Assert.True(StadtImProzess.Beginnen(ordner, u, erhalten.Add));
            Assert.True(StadtImProzess.Aktiv);
            Assert.Equal(Austausch.Ordner(ordner), StadtImProzess.Ordner);
            Assert.True(Directory.Exists(Austausch.Ordner(ordner)));
            Assert.Same(u, StadtImProzess.Uebergabe);
            // zweiter Druck waehrend die Stadt offen ist: nichts Neues
            Assert.False(StadtImProzess.Beginnen(ordner, u, erhalten.Add));
            var r = new Rueckgabe("opengl", 1, 2, 3, 4, "zurueck");
            Assert.True(StadtImProzess.Beenden(r));
            Assert.False(StadtImProzess.Beenden(r));
            Assert.Equal([r], erhalten);
            Assert.False(StadtImProzess.Aktiv);
            Assert.Null(StadtImProzess.Ordner);
            Assert.Null(StadtImProzess.Uebergabe);
            // zweite Runde im selben Prozess
            Assert.True(StadtImProzess.Beginnen(ordner, u, erhalten.Add));
            Assert.True(StadtImProzess.Beenden(null));
            Assert.Equal(vorher + 2, StadtImProzess.Runden);
            Assert.Equal(2, erhalten.Count);
        }
        finally
        {
            StadtImProzess.Beenden(null);
            Directory.Delete(ordner, recursive: true);
        }
    }

    [Fact]
    public void Rueckgabe_UmbauUndLernweg_WieDieApp()
    {
        var ordner = Path.Combine(Path.GetTempPath(), "stadt_rueckgabe_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(ordner);
        try
        {
            var e = new Lernplattform.Core.Daten.Einstellungen(ordner);
            // ohne Rueckgabe (Stadt lief nicht an): nichts gespeichert, keine Datei angelegt
            var leer = StadtRueckgabe.Verarbeiten(ordner, e, null);
            Assert.Equal("controller=nichts umbau=nein knoepfe=nichts lernweg=keiner fahrplan=keiner", leer.Zeile());
            Assert.False(File.Exists(e.Pfad));
            var weg = LernWeg.Karten("ae", "netze");
            var r = new Rueckgabe("opengl", 1, 2, 3, 4, "lernen") { UmbauGesehen = "umbau_1", LernWeg = weg, FahrplanKnopf = "laden:x" };
            var erg = StadtRueckgabe.Verarbeiten(ordner, e, r);
            Assert.True(erg.UmbauGespeichert);
            Assert.Same(weg, erg.LernWeg);
            Assert.Equal("laden:x", erg.FahrplanKnopf);
            // gleich wie die App: Wohnung.UmbauGesehen ueber Einstellungen.Aendern
            var erwartet = new JsonObject();
            Lernplattform.Core.Spiel.Wohnung.UmbauGesehen(erwartet, "umbau_1");
            foreach (var (k, v) in erwartet)
            {
                Assert.Equal(v!.ToJsonString(), e.Laden()[k]?.ToJsonString());
            }
        }
        finally
        {
            Directory.Delete(ordner, recursive: true);
        }
    }
}
