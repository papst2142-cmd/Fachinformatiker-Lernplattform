using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Stadtbau.Core;

namespace Stadtbau.Tests;

/// <summary>
/// V3b (Weisung P12-481, Nico 1a aus P12-460): Vorrat je Stadtteil fuer Grenzen live. Nach jedem zufaelligen Schritt (wie
/// <see cref="WerkzeugSchnellTests"/>: Strassen, Gebaeude, Gleise, Fluesse, Parks, Laternen verschoben) muss jede Kachel mit
/// Vorrat GENAU dieselben Netze (Ecken und Dreiecke Zahl fuer Zahl), Haeuser und Netzdaten ergeben wie der volle Bau ohne
/// Vorrat; an Stadt 1 (aktive Fassung), Fassung 0 und der Testkarte, im Winter mit Fest (Grenzen) und im Sommer. Gegenprobe der
/// Gegenprobe: eine falsch uebernommene Kachel macht den Vergleich rot.
/// </summary>
[Collection("Testkarte")]
public class KachelVorratTests
{
    public static TheoryData<string, int, bool> Faelle => new()
    {
        { "aktiv", 4, true }, { "aktiv", 2, false }, { "fassung0", 3, true }, { "testkarte", 3, true }, { "testkarte", 2, false },
    };

    private static Ansicht3D.Einstellung Einstellung(bool winter) => winter ? Ansicht3D.Einstellung.Grenzen : Ansicht3D.Einstellung.Standard;

    /// <summary>Unterschiede zwischen zwei Packungen (leer = gleich).</summary>
    private static List<string> Unterschiede(Nachlader.Paket[] a, Nachlader.Paket[] b)
    {
        var u = new List<string>();
        Assert.Equal(a.Length, b.Length);
        for (var i = 0; i < a.Length; i++)
        {
            var (x, y) = (a[i], b[i]);
            var name = x.Kachel.Name;
            if (x.Kachel != y.Kachel)
            {
                u.Add(name + ": andere Kachel");
                continue;
            }
            if (!x.Fest.Ecken.SequenceEqual(y.Fest.Ecken) || !x.Fest.Indizes.SequenceEqual(y.Fest.Indizes))
            {
                u.Add(name + ": festes Netz anders");
            }
            if (x.Bytes != y.Bytes)
            {
                u.Add(name + ": Netzdaten " + x.Bytes + " statt " + y.Bytes);
            }
            if (!x.Haeuser.Select(h => h.Haus).SequenceEqual(y.Haeuser.Select(h => h.Haus)))
            {
                u.Add(name + ": andere Haeuser");
                continue;
            }
            for (var h = 0; h < x.Haeuser.Count; h++)
            {
                var (n, m) = (x.Haeuser[h].Netz, y.Haeuser[h].Netz);
                if (!n.Ecken.SequenceEqual(m.Ecken) || !n.Indizes.SequenceEqual(m.Indizes))
                {
                    u.Add(name + ": Haus " + x.Haeuser[h].Haus.Id + " anders");
                }
            }
        }
        return u;
    }

    private static (Nachlader.Paket[] Mit, Nachlader.Paket[] Ohne) Packen(StadtFassung f, bool winter, StadtSzene.Vorrat? vorrat)
    {
        var szene = Ansicht3D.Bauen(f, Daten.Spiel, Einstellung(winter), vorrat).Szene;
        return szene.KachelnPacken(Stadtteile.Alle(szene.Breite, szene.Tiefe).ToList());
    }

    private static (Nachlader.Paket[] Mit, Nachlader.Paket[] Ohne) Voll(StadtFassung f, bool winter)
    {
        StadtSzene.KachelVorratAusFuerTests = true;
        try
        {
            return Packen(f, winter, null);
        }
        finally
        {
            StadtSzene.KachelVorratAusFuerTests = false;
        }
    }

    [Theory]
    [MemberData(nameof(Faelle))]
    public void NachJedemSchritt_JedeKachelGleichWieVollerBau(string welche, int schritte, bool winter)
    {
        var p = WerkzeugSchnellTests.Oeffnen(welche);
        var z = new Random(481);
        var vorrat = new StadtSzene.Vorrat();
        var (uebernommen, neu) = (0, 0);
        for (var s = 0; s <= schritte; s++)
        {
            if (s > 0)
            {
                p.AussenAendern("V3b Schritt", a => WerkzeugSchnellTests.Verschieben(a, z));
            }
            var f = p.Stand();
            var mitVorrat = Packen(f, winter, vorrat);
            var voll = Voll(f, winter);
            Assert.Empty(Unterschiede(mitVorrat.Mit, voll.Mit));
            Assert.Empty(Unterschiede(mitVorrat.Ohne, voll.Ohne));
            if (s > 0)
            {
                (uebernommen, neu) = (uebernommen + vorrat.KachelnUebernommen, neu + vorrat.KachelnNeu);
            }
        }
        // der Vorrat hat wirklich gewirkt (sonst prueft der Vergleich nichts): Kacheln uebernommen und Kacheln neu gebaut
        Assert.True(neu > 0, welche + ": keine Kachel neu gebaut");
        if (welche == "testkarte")
        {
            Assert.True(uebernommen > 0, welche + ": keine Kachel aus dem Vorrat");
        }
    }

    [Fact]
    public void GegenprobeDerGegenprobe_FalschUebernommeneKachel_IstRot()
    {
        var p = WerkzeugSchnellTests.Oeffnen("testkarte");
        var z = new Random(481);
        var vorrat = new StadtSzene.Vorrat();
        _ = Packen(p.Stand(), true, vorrat);
        p.AussenAendern("V3b Schritt", a => WerkzeugSchnellTests.Verschieben(a, z));
        var f = p.Stand();
        StadtSzene.KachelFalschUebernehmenFuerTests = true;
        (Nachlader.Paket[] Mit, Nachlader.Paket[] Ohne) falsch;
        try
        {
            falsch = Packen(f, true, vorrat);
        }
        finally
        {
            StadtSzene.KachelFalschUebernehmenFuerTests = false;
        }
        var voll = Voll(f, true);
        Assert.NotEmpty(Unterschiede(falsch.Mit, voll.Mit));
    }

    [Fact]
    public void GrenzenLive_MitVorrat_GleichWieOhne()
    {
        var p = WerkzeugSchnellTests.Oeffnen("testkarte");
        var z = new Random(4810);
        var vorrat = new StadtSzene.Vorrat();
        _ = GrenzenLive.Fuer(p.Stand(), Daten.Spiel, vorrat);
        p.AussenAendern("V3b Schritt", a => WerkzeugSchnellTests.Verschieben(a, z));
        var f = p.Stand();
        var mit = GrenzenLive.Fuer(f, Daten.Spiel, vorrat);
        Assert.True(vorrat.KachelnUebernommen > 0);
        StadtSzene.KachelVorratAusFuerTests = true;
        GrenzenLive ohne;
        try
        {
            ohne = GrenzenLive.Fuer(f, Daten.Spiel);
        }
        finally
        {
            StadtSzene.KachelVorratAusFuerTests = false;
        }
        Assert.Equal(ohne.Kacheln, mit.Kacheln);
        Assert.Equal(ohne.Felder, mit.Felder);
        Assert.Equal(ohne with { Kacheln = null, Felder = [] }, mit with { Kacheln = null, Felder = [] });
    }

    /// <summary>Kacheln, deren Netze (mit oder ohne Kleingruen) sich zwischen zwei vollen Packungen wirklich unterscheiden.</summary>
    private static int WirklichAnders((Nachlader.Paket[] Mit, Nachlader.Paket[] Ohne) a, (Nachlader.Paket[] Mit, Nachlader.Paket[] Ohne) b) =>
        Enumerable.Range(0, a.Mit.Length).Count(i => Unterschiede([a.Mit[i]], [b.Mit[i]]).Count > 0 || Unterschiede([a.Ohne[i]], [b.Ohne[i]]).Count > 0);

    /// <summary>
    /// Weisung P12-1020 (B2, Abdruck genauer): eine verschobene Laterne packt genau die Kacheln neu, deren Netze sich wirklich
    /// aendern (Rahmen ihrer Ecken statt Umkreis 3); jede Kachel bleibt gleich wie der volle Bau. Gegenprobe mit dem alten
    /// Umkreis: mindestens ein Schritt packt mehr Kacheln neu als noetig (sonst prueft der Test nichts).
    /// </summary>
    [Fact]
    public void Laterne_Verschoben_NurKachelnMitEchtemUnterschiedNeu()
    {
        var bericht = new List<string>();
        int Folge(bool grosszuegig, out int zuViel)
        {
            var p = WerkzeugSchnellTests.Oeffnen("aktiv");
            var vorrat = new StadtSzene.Vorrat();
            StadtSzene.KachelAbdruckGrosszuegigFuerTests = grosszuegig;
            try
            {
                _ = Packen(p.Stand(), false, vorrat);
                var vorher = Voll(p.Stand(), false);
                zuViel = 0;
                var schritte = 0;
                var anzahl = Aussen.Laternen(p.AussenStand).Count;
                for (var n = 0; n < anzahl && schritte < 6; n += Math.Max(1, anzahl / 6), schritte++)
                {
                    var nr = n;
                    p.AussenAendern("B2 Laterne", a =>
                    {
                        var l = (List<object?>)Aussen.Laternen(a)[nr]!;
                        l[0] = Py.F(l[0]) + 0.3;
                    });
                    var f = p.Stand();
                    var mitVorrat = Packen(f, false, vorrat);
                    var voll = Voll(f, false);
                    Assert.Empty(Unterschiede(mitVorrat.Mit, voll.Mit));
                    Assert.Empty(Unterschiede(mitVorrat.Ohne, voll.Ohne));
                    var echt = WirklichAnders(vorher, voll);
                    Assert.True(vorrat.KachelnNeu >= echt, "Schritt " + schritte + ": " + vorrat.KachelnNeu + " neu, " + echt + " wirklich anders");
                    zuViel += vorrat.KachelnNeu - echt;
                    bericht.Add((grosszuegig ? "alt " : "neu ") + nr + ": " + vorrat.KachelnNeu + "/" + echt);
                    vorher = voll;
                }
                return schritte;
            }
            finally
            {
                StadtSzene.KachelAbdruckGrosszuegigFuerTests = false;
            }
        }
        Assert.True(Folge(false, out var genau) > 0);
        Assert.True(genau == 0, string.Join("; ", bericht));
        _ = Folge(true, out var alt);
        Assert.True(alt > 0, "Gegenprobe: der Umkreis packte keine Kachel zu viel");
    }
}
