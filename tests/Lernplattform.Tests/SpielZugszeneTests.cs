using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.Core.Texte;
using Xunit;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.22.0 (V2 „Zug sichtbar“, Weisungen P12-463 bis P12-466): Szene am Bahnhof, Durchfahrt und Licht am Zug im Spielkern.
/// Abnahmesaetze: A1 der Zug faehrt auf dem Gleis ein und haelt genau dort, wo er bisher stand; A2 die Szene laeuft in der Reihenfolge
/// des Entwurfs (Einfahrt 4 s, Einsteigen 2 s, Abblenden 1 s) und schreibt genau ein Ereignis „Zug gefahren“; A4 waehrend der Szene
/// geht kein Schritt (Gehen, Bus, Tippen); A7 etwa alle 6 Minuten faehrt ein Zug ohne Fahrgast durch, haelt 4 s und faehrt weiter,
/// ohne Ereignis; Nico 3a: waehlt man „Zug nach …“ waehrend einer Durchfahrt, verlaesst dieser Zug zuegig (2 s) das Bild, danach
/// beginnt die Szene wie im Entwurf; A8 Licht nur in den Scheiben, Tuerfenster und Scheinwerfern.
/// </summary>
public sealed class SpielZugszeneTests
{
    private const string Kennung = "probe_klein";
    private const string Name = "Probe: kleine Stadt";

    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    internal static (StadtSpiel Spiel, Spielablauf Ablauf, List<int> Umsteigen) AmBahnhof()
    {
        var stadt1 = SpielPaketStaedteTests.Stadt1();
        var zaehler = 0;
        var ablauf = new Spielablauf(stadt1.Inhalt, new SpielSpeicher(() =>
        {
            zaehler += 7;
            return new DateTime(2026, 10, 1).AddSeconds(zaehler).ToString("yyyy-MM-dd HH:mm:ss", System.Globalization.CultureInfo.InvariantCulture);
        }));
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        Assert.True(stadt1.Gehen(ablauf, Stadt.Bahnhof).Ok);
        var plan = new List<FahrplanStadt> { new(null, ZugTexte.Stadt1, true), new(Kennung, Name, true) };
        var spiel = new StadtSpiel(stadt1, ablauf, Grafik) { Fahrplan = () => plan };
        spiel.FahrplanNeu();
        var umsteigen = new List<int>();
        spiel.ZugUmsteigen += () => umsteigen.Add(ablauf.Stand.Verlauf.Count);
        return (spiel, ablauf, umsteigen);
    }

    private static void Laufen(StadtSpiel spiel, double sekunden, double schritt = 1.0 / 30)
    {
        for (var t = 0.0; t < sekunden - 1e-9; t += schritt)
        {
            spiel.ZugTakt(schritt);
        }
    }

    /// <summary>Bilder zu 1/30 s, bis der Schritt <paramref name="schritt"/> vorbei ist (hoechstens 30 s); Rueckgabe Sekunden.</summary>
    private static double Bis(StadtSpiel spiel, StadtSpiel.Zugschritte schritt)
    {
        var t = 0.0;
        while (spiel.Zugschritt == schritt && t < 30)
        {
            spiel.ZugTakt(1.0 / 30);
            t += 1.0 / 30;
        }
        return t;
    }

    /// <summary>A1: der Zug steht nach der Einfahrt genau dort, wo das Modell bisher stand (Lagen gleich den Stuecken der Stadt).</summary>
    [Fact]
    public void Zugbahn_HaltGenauAnDerAltenStelle_EinUndAusfahrt()
    {
        var (spiel, _, _) = AmBahnhof();
        var bahn = spiel.Szene.Zug!;
        Assert.Equal(3, bahn.Wagen.Count);
        var lagen = new Matrix4x4[bahn.Wagen.Count];
        bahn.Lagen(spiel.Szene, bahn.HaltVorne, lagen);
        for (var k = 0; k < lagen.Length; k++)
        {
            Assert.Equal(spiel.Szene.Stuecke[bahn.StueckeVon + k].Lage, lagen[k]);
            Assert.True(spiel.Szene.IstZug(bahn.StueckeVon + k));
        }
        Assert.False(spiel.Szene.IstZug(bahn.StueckeBis));
        Assert.NotEqual(bahn.HaltVorne, bahn.Einfahrt(0));
        Assert.Equal(bahn.HaltVorne, bahn.Einfahrt(Zugbahn.EinfahrtSekunden));
        // die Einfahrt bremst gleichmaessig: der Weg zum Halt wird immer kleiner
        var vorher = float.MaxValue;
        for (var t = 0.0; t <= Zugbahn.EinfahrtSekunden; t += 0.25)
        {
            var rest = MathF.Abs(bahn.Einfahrt(t) - bahn.HaltVorne);
            Assert.True(rest <= vorher);
            vorher = rest;
        }
        Assert.Equal(bahn.HaltVorne, bahn.Ausfahrt(0));
        Assert.Null(bahn.Ausfahrt(Zugbahn.AusfahrtHoechstens));
        Assert.Null(bahn.Raeumen(bahn.HaltVorne, Zugbahn.RaeumenSekunden));
        Assert.Null(bahn.Raeumen(bahn.HaltVorne, Zugbahn.RaeumenSekunden * 0.999));
        Assert.Equal(bahn.HaltVorne, bahn.Raeumen(bahn.HaltVorne, 0));
    }

    /// <summary>A2 und A4: Reihenfolge der Szene, genau ein Ereignis, kein Schritt waehrend der Szene, danach wieder frei.</summary>
    [Fact]
    public void Szene_Reihenfolge_EinEreignis_GesperrtWaehrendDerSzene()
    {
        var (spiel, ablauf, umsteigen) = AmBahnhof();
        Assert.Null(spiel.ZugVorne);   // im Spiel ist der Bahnsteig ohne Fahrt leer
        var zeilenVorher = ablauf.Stand.Verlauf.Count;
        Assert.Equal(StadtGrund.Ok, spiel.ZugszeneBeginnen(Kennung, Name));
        Assert.Equal(StadtSpiel.Zugschritte.Einfahrt, spiel.Zugschritt);
        Assert.Equal(ZugTexte.Format(ZugTexte.FaehrtEin, Name), spiel.Zeile);
        Assert.Empty(spiel.Knoepfe);
        Assert.NotNull(spiel.ZugVorne);
        // gesperrt: Gehen, Bus und eine zweite Szene
        var ort = spiel.Szene.Orte.First(o => o.Id != Stadt.Bahnhof).Id;
        Assert.NotEqual(StadtGrund.Ok, spiel.GeheZu(ort));
        Assert.Equal(StadtSpiel.Zugschritte.Einfahrt, spiel.Zugschritt);
        Assert.Equal(StadtGrund.Unbekannt, spiel.ZugszeneBeginnen(Kennung, Name));
        var zeit = Bis(spiel, StadtSpiel.Zugschritte.Einfahrt);
        Assert.True(zeit >= Zugbahn.EinfahrtSekunden - 1e-6, "Einfahrt " + zeit);
        Assert.Equal(StadtSpiel.Zugschritte.Einsteigen, spiel.Zugschritt);
        Assert.Equal(spiel.Szene.Zug!.HaltVorne, spiel.ZugVorne);
        Assert.Equal(ZugTexte.Format(ZugTexte.Einsteigen, Name), spiel.Zeile);
        zeit = Bis(spiel, StadtSpiel.Zugschritte.Einsteigen);
        Assert.True(zeit >= Zugbahn.EinsteigenSekunden - 1e-6 && zeit < Zugbahn.EinsteigenSekunden + 0.1, "Einsteigen " + zeit);
        Assert.True(spiel.FigurImZug);
        Assert.True(spiel.Zugschritt == StadtSpiel.Zugschritte.Abblenden);
        Assert.Empty(umsteigen);
        Laufen(spiel, Zugbahn.AbblendenSekunden + 0.2);
        Assert.Single(umsteigen);
        Assert.Equal(1, spiel.ZugBlende!.Value.Deckung, 6);
        Assert.Equal(ZugTexte.Format(ZugTexte.FahrtNach, Name), spiel.ZugBlende!.Value.Oben);
        // bis hier kein Ereignis; die Sitzung faehrt jetzt (genau ein Ereignis)
        Assert.Equal(zeilenVorher, ablauf.Stand.Verlauf.Count);
        Assert.Equal(StadtGrund.Ok, spiel.ZugFahren(Kennung, Name));
        Assert.Equal(zeilenVorher + 1, ablauf.Stand.Verlauf.Count);
        Assert.Equal(Ereignisse.ZugGefahren, ablauf.Stand.Verlauf[^1].Art);
        Laufen(spiel, 5);
        Assert.Single(umsteigen);   // nur einmal je Szene
        Assert.Equal(zeilenVorher + 1, ablauf.Stand.Verlauf.Count);
    }

    /// <summary>
    /// A2: die Mitte der Figur ist in keinem Bild der Szene (bis sie im Zug ist) und nach der Ankunft im Grundriss eines Wagens (an
    /// seiner Lage in diesem Bild). Hat sie den Bahnsteig erreicht, bleibt sie dort (Abstand zur Gleismitte quer mindestens die halbe
    /// Wagenbreite; an der Tuer steht sie knapp 0,2 m vor der Wand, wie im Entwurf 02), auch nach der Ankunft. Auf dem Weg zum Bahnsteig quert sie das Gleis nur auf dem
    /// Laufraster der Stadt (wie bisher beim Gehen) und nie dort, wo gerade ein Wagen ist.
    /// </summary>
    [Fact]
    public void Figur_NieImWagen_AufDemBahnsteigNieImGleis()
    {
        var quer = StadtSzene.ZugBreite / 2;
        string? Fund(StadtSpiel s, bool bahnsteig)
        {
            var bahn = s.Szene.Zug!;
            var p = new Vector2(s.FigurX, s.FigurZ);
            if (bahnsteig && Vector2.Dot(p - bahn.Mitte, bahn.Seite) < quer)
            {
                return $"im Gleis bei {p}";
            }
            if (s.ZugVorne is not { } vorne)
            {
                return null;
            }
            var lagen = new Matrix4x4[bahn.Wagen.Count];
            bahn.Lagen(s.Szene, vorne, lagen);
            for (var k = 0; k < lagen.Length; k++)
            {
                Assert.True(Matrix4x4.Invert(lagen[k], out var inv));
                var l = Vector3.Transform(new Vector3(p.X, lagen[k].M42, p.Y), inv);
                var w = bahn.Wagen[k];
                if (l.X >= w.Min.X && l.X <= w.Max.X && l.Z >= w.Min.Z && l.Z <= w.Max.Z)
                {
                    return $"im Wagen {k} bei {p}";
                }
            }
            return null;
        }
        var (spiel, _, _) = AmBahnhof();
        Assert.Equal(StadtGrund.Ok, spiel.ZugszeneBeginnen(Kennung, Name));
        var bahnsteig = false;
        var bilder = 0;
        while (!spiel.FigurImZug && bilder < 30 * 20)
        {
            bahnsteig |= Vector2.Dot(new Vector2(spiel.FigurX, spiel.FigurZ) - spiel.Szene.Zug!.Mitte, spiel.Szene.Zug.Seite) >= quer
                && spiel.Zugschritt == StadtSpiel.Zugschritte.Einsteigen;
            var fund = Fund(spiel, bahnsteig);
            Assert.True(fund is null, fund);
            spiel.ZugTakt(1.0 / 30);
            bilder++;
        }
        Assert.True(spiel.FigurImZug);
        Assert.True(bahnsteig);
        // Ankunft (hier derselbe Bahnhof): vom Aufblenden bis nach der Ausfahrt auf dem Bahnsteig, nie im Wagen
        var (an, _, _) = AmBahnhof();
        an.ZugAnkunft(Kennung, Name, 12);
        for (var t = 0; t < 30 * 10; t++)
        {
            var fund = Fund(an, true);
            Assert.True(fund is null, fund);
            an.ZugTakt(1.0 / 30);
        }
        // Gegenprobe: mitten auf dem Gleis neben dem haltenden Zug meldet die Pruefung einen Fund
        var g = AmBahnhof().Spiel;
        g.DurchfahrtJetzt();
        Laufen(g, Zugbahn.EinfahrtSekunden + 0.1);
        g.HinstellenFuerTests(g.Szene.Zug!.Mitte.X, g.Szene.Zug.Mitte.Y);
        Assert.NotNull(Fund(g, false));
    }

    /// <summary>Ankunft: aufblenden, die Figur steht am Bahnsteig, der Zug faehrt aus und ist danach weg; dann ist alles wieder frei.</summary>
    [Fact]
    public void Ankunft_Aufblenden_Ausfahrt_DanachFrei()
    {
        var (spiel, ablauf, _) = AmBahnhof();
        var bahn = spiel.Szene.Zug!;
        spiel.ZugAnkunft(Kennung, Name, 12);
        Assert.Equal(StadtSpiel.Zugschritte.Aufblenden, spiel.Zugschritt);
        Assert.Equal(ZugTexte.Format(ZugTexte.AnkunftIn, Name), spiel.ZugBlende!.Value.Oben);
        Assert.Equal((bahn.Ausstieg.X, bahn.Ausstieg.Y), (spiel.FigurX, spiel.FigurZ));
        Assert.Equal(bahn.HaltVorne, spiel.ZugVorne);
        var zeilen = ablauf.Stand.Verlauf.Count;
        Laufen(spiel, Zugbahn.AufblendenSekunden + 0.1);
        Assert.Equal(StadtSpiel.Zugschritte.Ausfahrt, spiel.Zugschritt);
        Laufen(spiel, Zugbahn.AusfahrtSekunden + 0.1);
        Assert.False(spiel.ZugszeneAktiv);
        Laufen(spiel, Zugbahn.AusfahrtHoechstens);
        Assert.Null(spiel.ZugVorne);
        Assert.False(spiel.ZugBewegt);
        Assert.Equal(zeilen, ablauf.Stand.Verlauf.Count);
    }

    /// <summary>A7 (Nico 1c, 2a): Durchfahrt alle 6 Minuten echter Zeit, 4 s Halt, dann weiter bis weg; kein Ereignis, keine Spielzeit.</summary>
    [Fact]
    public void Durchfahrt_AlleSechsMinuten_HaltVierSekunden_OhneEreignis()
    {
        var (spiel, ablauf, _) = AmBahnhof();
        var bahn = spiel.Szene.Zug!;
        var zeilen = ablauf.Stand.Verlauf.Count;
        var uhr = spiel.Jetzt.Uhr;
        // knapp unter 6 Minuten: noch kein Zug (Bilder mit 0,5 s zaehlen voll, die Uhr zaehlt echte Zeit)
        Laufen(spiel, Zugbahn.DurchfahrtAbstand - 1, 0.5);
        Assert.False(spiel.DurchfahrtAktiv);
        Assert.Null(spiel.ZugVorne);
        Laufen(spiel, 1.5, 0.5);
        Assert.True(spiel.DurchfahrtAktiv);
        Assert.NotNull(spiel.ZugVorne);
        Laufen(spiel, Zugbahn.EinfahrtSekunden + 0.1);
        Assert.Equal(bahn.HaltVorne, spiel.ZugVorne);
        Laufen(spiel, Zugbahn.DurchfahrtHalt - 0.5);
        Assert.Equal(bahn.HaltVorne, spiel.ZugVorne);   // haelt noch
        Laufen(spiel, 1);
        Assert.NotEqual(bahn.HaltVorne, spiel.ZugVorne);   // faehrt weiter
        Laufen(spiel, Zugbahn.AusfahrtHoechstens);
        Assert.Null(spiel.ZugVorne);
        Assert.False(spiel.DurchfahrtAktiv);
        Assert.Equal(zeilen, ablauf.Stand.Verlauf.Count);
        Assert.Equal(uhr, spiel.Jetzt.Uhr);
        Assert.True(spiel.DurchfahrtUhr < Zugbahn.AusfahrtHoechstens);   // die Uhr zaehlt fuer den naechsten Zug neu (ab dem Ende)
        // ohne Fahrplan (Werkzeug, Tests) faehrt nichts durch, der Zug steht wie bisher am Bahnsteig
        var ohne = new StadtSpiel(spiel.Stadt, ablauf, Grafik);
        ohne.DurchfahrtJetzt();
        Assert.False(ohne.ZugTakt(0.1));
        Assert.Equal(bahn.HaltVorne, ohne.ZugVorne);
    }

    /// <summary>
    /// A7: was sich bewegt, zaehlt den Zug mit (ein Aufruf, alle Wagen), sobald er zu sehen ist; sitzt die Figur im Zug, zaehlen sie
    /// und ihr Kreis nicht mehr (das Spiel zeichnet sie dann nicht).
    /// </summary>
    [Fact]
    public void Bewegt_ZaehltDenZug_UndOhneFigurImZug()
    {
        var (spiel, _, _) = AmBahnhof();
        var ohne = StadtbauSpiel.Bewegt(spiel, fern: false, uhr: 12 * 60);
        Assert.Null(spiel.ZugVorne);
        Assert.True(spiel.Szene.ZugDreiecke > 0);
        spiel.DurchfahrtJetzt();
        Laufen(spiel, Zugbahn.EinfahrtSekunden + 0.1);
        Assert.NotNull(spiel.ZugVorne);
        var mit = StadtbauSpiel.Bewegt(spiel, fern: false, uhr: 12 * 60);
        Assert.Equal(ohne.Dreiecke + spiel.Szene.ZugDreiecke, mit.Dreiecke);
        Assert.Equal(ohne.Aufrufe + 1, mit.Aufrufe);
        // Szene bis „im Zug“: Zug zaehlt, Figur (2 Aufrufe) und Kreis (1 Aufruf) nicht
        var (szene, _, _) = AmBahnhof();
        Assert.Equal(StadtGrund.Ok, szene.ZugszeneBeginnen(Kennung, Name));
        Bis(szene, StadtSpiel.Zugschritte.Einfahrt);
        Bis(szene, StadtSpiel.Zugschritte.Einsteigen);
        Assert.True(szene.FigurImZug);
        Assert.NotNull(szene.ZugVorne);
        var imZug = StadtbauSpiel.Bewegt(szene, fern: false, uhr: 12 * 60);
        Assert.Equal(ohne.Aufrufe + 1 - 3, imZug.Aufrufe);
        Assert.True(imZug.Dreiecke < ohne.Dreiecke + szene.Szene.ZugDreiecke);
    }

    /// <summary>Nico 3a: „Zug nach …“ waehrend einer Durchfahrt: der Zug verlaesst in 2 s das Bild, dann beginnt die Szene mit der Einfahrt.</summary>
    [Theory]
    [InlineData(0.5)]
    [InlineData(5.0)]
    [InlineData(9.0)]
    public void SzeneWaehrendDurchfahrt_ZugRaeumtErst(double nachSekunden)
    {
        var (spiel, _, _) = AmBahnhof();
        var bahn = spiel.Szene.Zug!;
        spiel.DurchfahrtJetzt();
        Laufen(spiel, nachSekunden);
        Assert.True(spiel.DurchfahrtAktiv);
        Assert.Equal(StadtGrund.Ok, spiel.ZugszeneBeginnen(Kennung, Name));
        Assert.Equal(StadtSpiel.Zugschritte.Raeumen, spiel.Zugschritt);
        Assert.False(spiel.DurchfahrtAktiv);
        var x0 = (spiel.FigurX, spiel.FigurZ);
        Laufen(spiel, Zugbahn.RaeumenSekunden - 0.2);
        Assert.Equal(StadtSpiel.Zugschritte.Raeumen, spiel.Zugschritt);
        Assert.Equal(x0, (spiel.FigurX, spiel.FigurZ));   // die Figur wartet, bis der Zug weg ist
        Laufen(spiel, 0.3);
        Assert.Equal(StadtSpiel.Zugschritte.Einfahrt, spiel.Zugschritt);
        // die Einfahrt beginnt von vorn: der neue Zug steht noch weiter weg als nach 0,5 s Einfahrt
        Assert.True(MathF.Abs(spiel.ZugVorne!.Value - bahn.HaltVorne) > MathF.Abs(bahn.Einfahrt(0.5) - bahn.HaltVorne));
    }

    /// <summary>A8: Licht nur auf Scheiben (alle Ecken in Glasfarbe, Seitenwand), Tuerfenster und Scheinwerfern; Rahmen nie.</summary>
    [Fact]
    public void Licht_NurGlasTuerfensterScheinwerfer()
    {
        foreach (var name in new[] { Zuglicht.Kopf, Zuglicht.Mitte, "train-electric-city-c" })
        {
            var m = Grafik.Modell(name)!;
            var licht = 0;
            for (var d = 0; d < m.Dreiecke; d++)
            {
                if (!Zuglicht.Leuchtet(m, d))
                {
                    continue;
                }
                licht++;
                if (Zuglicht.IstScheinwerfer(m, d))
                {
                    Assert.Equal(Zuglicht.Kopf, name);
                    continue;
                }
                if (Zuglicht.IstTuerfenster(m, d))
                {
                    Assert.Equal(Zuglicht.Mitte, name);
                    continue;
                }
                for (var k = 0; k < 3; k++)
                {
                    var c = m.EckFarbe(d, k) * 255f;
                    Assert.True(Zuglicht.IstGlasFarbe(c.X, c.Y, c.Z), $"{name} Dreieck {d} Ecke {k}: {c}");
                }
            }
            Assert.True(licht > 0, name);
        }
        // Gegenprobe: der lavendelfarbene Rahmen ist keine Glasfarbe, das Glas schon
        Assert.False(Zuglicht.IstGlasFarbe(189, 197, 237));
        Assert.True(Zuglicht.IstGlasFarbe(183, 212, 246));
        Assert.True(Zuglicht.IstGlasFarbe(132, 172, 228));
        // Nico 1a/2a (Weisung P12-469): Licht an wie Entwurf 2, Scheinwerfer Fassung A (nur die Lampen, keine Kaesten)
        Assert.True(Zuglicht.An);
        Assert.False(Zuglicht.MitKaesten);
        // im Netz des Zugs tragen genau die leuchtenden Dreiecke die Leuchtmarke (Farbe >= Marke), alle anderen nicht
        var (spiel, _, _) = AmBahnhof();
        var hell = 0;
        var dunkel = 0;
        foreach (var n in spiel.Szene.ZugNetze())
        {
            for (var e = 0; e < n.AnzahlEcken; e++)
            {
                var r = n.Ecken[(e * Netz.Zahlen) + 6];
                if (r >= Nachtlicht.Marke)
                {
                    hell++;
                }
                else
                {
                    dunkel++;
                }
            }
        }
        Assert.True(hell > 0);
        Assert.True(dunkel > hell);
    }
}

/// <summary>
/// Welle A 1.22.0 (V2, Belastungsprobe): jede Aktion der Liste <see cref="Aktionen"/> in jedem Schritt der Szene am Bahnhof
/// (Raeumen nach einer Durchfahrt, Einfahrt, Einsteigen, Abblenden), an den Spieltagen 1 bis 3. Kein Absturz, kein Ereignis waehrend
/// der Szene, die Szene laeuft weiter; am Ende genau ein Ereignis „Zug gefahren“. Gegenprobe: ohne Sperre meldet die Probe Funde.
/// </summary>
public sealed class SpielZugszeneBelastungTests
{
    private const string Kennung = "probe_klein";
    private const string Name = "Probe: kleine Stadt";

    /// <summary>Die Aktionen der Probe; jede gibt true zurueck, wenn sie etwas getan hat (waehrend der Szene ein Fund).</summary>
    internal static readonly (string Name, Func<StadtSpiel, string, bool> Tun)[] Aktionen =
    [
        ("Gehen", (s, ort) => s.GeheZu(ort) == StadtGrund.Ok),
        ("Punkt", (s, _) => s.GeheZu(s.FigurX + 0.5, s.FigurZ + 0.5)),
        ("Bus", (s, ort) => s.MitBusZu(ort) == StadtGrund.Ok),
        ("Betreten", (s, _) => s.Betreten()),
        ("Zweite Szene", (s, _) => s.ZugszeneBeginnen(Kennung, Name) == StadtGrund.Ok),
        ("Durchfahrt", (s, _) =>
        {
            s.DurchfahrtJetzt();
            s.ZugTakt(0.01);
            return s.DurchfahrtAktiv;
        }),
    ];

    internal static List<string> Probe(long[] tage)
    {
        var funde = new List<string>();
        var stadt1 = SpielPaketStaedteTests.Stadt1();
        var ablauf = new Spielablauf(stadt1.Inhalt, new SpielSpeicher(() => "2026-10-01 08:00:00"));
        ablauf.Profil("Probe", new PyObjekt { { "haut", "hell" }, { "frisur", "kurz" }, { "haarfarbe", "braun" }, { "oberteil", "cyan" }, { "kreis", "cyan" } }, Ereignisse.Normal);
        var plan = new List<FahrplanStadt> { new(null, ZugTexte.Stadt1, true), new(Kennung, Name, true) };
        var grafik = SpielGrafikTests.Bibliothek.Value;
        foreach (var tag in tage)
        {
            var schritte = new[] { StadtSpiel.Zugschritte.Raeumen, StadtSpiel.Zugschritte.Einfahrt, StadtSpiel.Zugschritte.Einsteigen, StadtSpiel.Zugschritte.Abblenden };
            foreach (var schritt in schritte)
            {
                if (stadt1.Stand(ablauf.Stand).Ort != Stadt.Bahnhof && !stadt1.Gehen(ablauf, Stadt.Bahnhof).Ok)
                {
                    funde.Add($"Tag {tag}: nicht am Bahnhof");
                    return funde;
                }
                var spiel = new StadtSpiel(stadt1, ablauf, grafik) { Fahrplan = () => plan };
                spiel.FahrplanNeu();
                var ort = spiel.Szene.Orte.First(o => o.Id != Stadt.Bahnhof && o.Id != stadt1.Heim).Id;
                var umsteigen = 0;
                spiel.ZugUmsteigen += () => umsteigen++;
                if (schritt == StadtSpiel.Zugschritte.Raeumen)
                {
                    spiel.DurchfahrtJetzt();
                    spiel.ZugTakt(0.05);
                }
                if (spiel.ZugszeneBeginnen(Kennung, Name) != StadtGrund.Ok)
                {
                    funde.Add($"Tag {tag}, {schritt}: Szene beginnt nicht");
                    continue;
                }
                for (var i = 0; i < 400 && spiel.Zugschritt != schritt; i++)
                {
                    spiel.ZugTakt(1.0 / 30);
                }
                var zeilen = ablauf.Stand.Verlauf.Count;
                foreach (var (name, tun) in Aktionen)
                {
                    try
                    {
                        var vorher = spiel.Zugschritt;
                        if (tun(spiel, ort))
                        {
                            funde.Add($"Tag {tag}, {schritt}, {name}: waehrend der Szene moeglich");
                        }
                        if (!spiel.ZugszeneAktiv || spiel.Zugschritt < vorher)
                        {
                            funde.Add($"Tag {tag}, {schritt}, {name}: Szene unterbrochen ({spiel.Zugschritt})");
                        }
                        if (ablauf.Stand.Verlauf.Count != zeilen)
                        {
                            funde.Add($"Tag {tag}, {schritt}, {name}: Zeile geschrieben ({ablauf.Stand.Verlauf[^1].Art})");
                            zeilen = ablauf.Stand.Verlauf.Count;
                        }
                    }
                    catch (Exception e)
                    {
                        funde.Add($"Tag {tag}, {schritt}, {name}: {e.GetType().Name} {e.Message}");
                    }
                }
                // die Szene zu Ende: ganz dunkel faehrt die Sitzung (genau ein Ereignis), zurueck mit dem alten Weg
                for (var i = 0; i < 600 && umsteigen == 0; i++)
                {
                    spiel.ZugTakt(1.0 / 30);
                }
                if (umsteigen != 1)
                {
                    funde.Add($"Tag {tag}, {schritt}: Umsteigen {umsteigen} mal");
                    continue;
                }
                if (spiel.ZugFahren(Kennung, Name) != StadtGrund.Ok || ablauf.Stand.Verlauf.Count != zeilen + 1 || ablauf.Stand.Verlauf[^1].Art != Ereignisse.ZugGefahren)
                {
                    funde.Add($"Tag {tag}, {schritt}: nicht genau ein Ereignis „Zug gefahren“");
                }
                var paket = SpielPaketStaedteTests.PaketStadt(stadt1);
                if (!paket.Zug(ablauf, Stadt.Bahnhof, ZugTexte.Stadt1).Ok)
                {
                    funde.Add($"Tag {tag}, {schritt}: zurueck nach Stadt 1 geht nicht");
                    return funde;
                }
            }
            ablauf.Log(Ereignisse.Feierabend, new PyObjekt { { "tag", tag }, { "gehalt", 0L } });
        }
        return funde;
    }

    [Fact]
    public void JedeAktion_JederSchritt_DreiTage_OhneFund()
    {
        Assert.Contains(Aktionen, a => a.Name == "Gehen");
        Assert.Contains(Aktionen, a => a.Name == "Durchfahrt");
        var funde = Probe([1, 2, 3]);
        Assert.True(funde.Count == 0, string.Join("\n", funde));
    }

    [Fact]
    public void Gegenprobe_OhneSperre_WirdGemeldet()
    {
        StadtSpiel.ZugSperreAusFuerTests = true;
        try
        {
            Assert.Contains(Probe([1]), f => f.Contains("Gehen: waehrend der Szene moeglich", StringComparison.Ordinal));
        }
        finally
        {
            StadtSpiel.ZugSperreAusFuerTests = false;
        }
    }
}
