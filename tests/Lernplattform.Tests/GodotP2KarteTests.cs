using System.Numerics;
using System.Text.RegularExpressions;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2, Teil P2-B3 (Weisung GP-59): die Karte im Godot-Spiel zeigt dasselbe wie der Reiter „Karte“ des bisherigen Spiel-Handys
/// (gleiche Orte und Nummern, Questziel-Marke, Figur, Farben) und Antippen eines Orts laesst die Figur zu genau diesem Ort gehen.
/// </summary>
public sealed partial class GodotP2KarteTests
{
    private const float Breite = 436f;

    private static StadtSpiel NeuesSpiel(TempOrdner ordner) => GodotP2KameraTests.SpielMitFigur(ordner.Pfad).Spiel!;

    private static Questlog.Eintrag Auftrag(string ziel) => new("t", "Titel", "Geber", "Ort", "", false, [], false, ziel);

    /// <summary>Jeder Ort steht mit derselben Nummer und demselben Namen in der Liste wie im bisherigen Spiel.</summary>
    [Fact]
    public void Eintraege_GleicheOrteUndTexte()
    {
        using var ordner = new TempOrdner();
        var spiel = NeuesSpiel(ordner);
        var offen = Questlog.Offen(spiel);
        var m = new KarteModell(spiel, offen);
        var soll = new StadtKarte(spiel.Szene, offen.Where(e => e.Ziel is not null).Select(e => e.Ziel!).ToHashSet());
        Assert.NotEmpty(m.Eintraege);
        Assert.Equal(soll.Orte.Select(o => o.Id), m.Eintraege.Select(e => e.Id));
        for (var i = 0; i < soll.Orte.Count; i++)
        {
            Assert.Equal($"{soll.Orte[i].Nr}  {soll.Orte[i].Name}", m.Eintraege[i].Knopf);
            Assert.Equal(soll.Orte[i].Aufgabe, m.Eintraege[i].Aufgabe);
            Assert.Equal(string.Format(soll.Orte[i].Aufgabe ? KarteTexte.EintragNameAufgabe : KarteTexte.EintragName, soll.Orte[i].Name),
                m.Eintraege[i].Vorlesen);
        }
        Assert.Equal(KarteTexte.Antippen, KarteModell.Hinweis);
        Assert.Equal(m.Legende.Count == 4, spiel.Szene.StadtteilNamen.Count > 0);
        Assert.Equal(StadtKarte.Figur(spiel), m.Figur);
    }

    /// <summary>Ein offener Auftrag mit Ziel setzt die lila Marke „!“ an genau diesen Ort (Karte und Liste).</summary>
    [Fact]
    public void Questziel_MarkeAmZielort()
    {
        using var ordner = new TempOrdner();
        var spiel = NeuesSpiel(ordner);
        var ziel = new StadtKarte(spiel.Szene, new HashSet<string>()).Orte[2].Id;
        var m = new KarteModell(spiel, [Auftrag(ziel)]);
        Assert.Equal([ziel], m.Eintraege.Where(e => e.Aufgabe).Select(e => e.Id));
        var formen = m.Zeichnung(Breite, 1f);
        var lila = formen.Where(f => f.Art == KarteModell.Art.Kreis && f.Fuellung == KarteModell.Lila).ToList();
        Assert.Single(lila);
        var marke = m.MarkeVon(ziel, Breite, 1f)!.Value;
        var r = StadtKarte.MarkeRadius;
        Assert.Equal(new Vector2(marke.X + r, marke.Y - r), lila[0].Punkte[0]);
        Assert.Contains(formen, f => f.Art == KarteModell.Art.TextMitte && f.Text == "!");
    }

    /// <summary>Die Zeichnung hat dieselben Teile in derselben Reihenfolge wie das bisherige Kartenbild.</summary>
    [Fact]
    public void Zeichnung_AlleTeileWieDasBisherigeBild()
    {
        using var ordner = new TempOrdner();
        var spiel = NeuesSpiel(ordner);
        var m = new KarteModell(spiel, []);
        var sz = spiel.Szene;
        var formen = m.Zeichnung(Breite, 1.25f);
        var orte = m.Karte.Orte.Count;
        var haeuser = sz.Haeuser.Count(h => m.Karte.Orte.All(o => o.Id != h.Id));
        var zahl = 1 + sz.Parks.Count + sz.Teiche.Count + sz.Fluesse.Count + sz.Gleise.Count + (2 * sz.Strassen.Count) + haeuser + orte
            + (2 * sz.StadtteilNamen.Count) + (2 * sz.Haltestellen.Count) + (2 * orte) + 2;
        Assert.Equal(zahl, formen.Count);
        Assert.Equal(KarteModell.Gras, formen[0].Fuellung);
        Assert.Equal(new Vector2(sz.Breite, sz.Tiefe) * m.Massstab(Breite), formen[0].Punkte[1]);
        // zuletzt der Ring der Figur (cyan) und ihr Punkt
        Assert.Equal(KarteModell.Cyan, formen[^2].Rand);
        Assert.Equal(StadtKarte.Bild(m.Figur, m.Massstab(Breite)), formen[^1].Punkte[0]);
        Assert.Equal(15f, formen[^2].Radius, 3);
        // die Nummern der Orte in Reihenfolge
        var nummern = formen.Where(f => f.Art == KarteModell.Art.TextMitte && f.Text != "H" && f.Text != "!").Select(f => f.Text);
        Assert.Equal(m.Karte.Orte.Select(o => o.Nr.ToString()), nummern);
        Assert.Equal(m.Hoehe(Breite), Breite * sz.Tiefe / sz.Breite, 3);
    }

    [GeneratedRegex(@"IBrush (\w+) = new SolidColorBrush\(Color\.From(?:Argb|Rgb)\(([\d, ]+)\)\)")]
    private static partial Regex Pinsel();

    /// <summary>Alle Farben gleich denen des bisherigen Kartenbilds (aus der Datei der App gelesen; ARGB dort, RGBA hier).</summary>
    [Fact]
    public void Farben_WieDasBisherigeBild()
    {
        var text = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "StadtKarteBild.cs"));
        var treffer = Pinsel().Matches(text);
        Assert.True(treffer.Count >= 16);
        foreach (Match t in treffer)
        {
            var name = t.Groups[1].Value;
            var z = t.Groups[2].Value.Split(',').Select(s => byte.Parse(s.Trim())).ToArray();
            var soll = z.Length == 4 ? new KarteModell.Farbe(z[1], z[2], z[3], z[0]) : new KarteModell.Farbe(z[0], z[1], z[2]);
            var feld = typeof(KarteModell).GetField(name);
            Assert.True(feld is not null, name);
            Assert.Equal(soll, (KarteModell.Farbe)feld!.GetValue(null)!);
        }
    }

    /// <summary>Antippen jeder Marke trifft ihren Ort; danach geht die Figur genau dorthin wie im bisherigen Spiel (GeheZu).</summary>
    [Fact]
    public void Antippen_FigurGehtZumOrt()
    {
        using var ordnerA = new TempOrdner();
        using var ordnerB = new TempOrdner();
        var a = NeuesSpiel(ordnerA);
        var b = NeuesSpiel(ordnerB);
        var m = new KarteModell(a, []);
        foreach (var e in m.Eintraege)
        {
            var p = m.MarkeVon(e.Id, Breite, 1f)!.Value;
            Assert.Equal(e.Id, m.Treffer(p, Breite, 1f));
        }
        Assert.Null(m.Treffer(new Vector2(-50, -50), Breite, 1f));
        var ziel = m.Eintraege.First(e => !e.Hier).Id;
        Assert.True(KarteModell.Ausfuehren(a, m.Treffer(m.MarkeVon(ziel, Breite, 1f)!.Value, Breite, 1f), null));
        b.GeheZu(ziel);
        Assert.Equal(b.Geht, a.Geht);
        Assert.True(a.Geht);
        for (var i = 0; i < 20; i++)
        {
            a.Fortschreiten(0.1);
            b.Fortschreiten(0.1);
        }
        Assert.Equal(b.FigurX, a.FigurX, 4);
        Assert.Equal(b.FigurZ, a.FigurZ, 4);
        Assert.False(KarteModell.Ausfuehren(a, null, null));
    }
}
