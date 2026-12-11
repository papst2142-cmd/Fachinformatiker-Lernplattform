using System.Numerics;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Stadtbau;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 3 Welle 3a T1 (Teil P3-V, Plan P3 Abschnitt 1 und 3): Autos, Ampellichter und Festgestalten im Godot-Teil wie das Spiel der App.
/// Abnahmesaetze: V1 nach N festen Schritten stehen die Autos in Godot genau dort, wohin die Engine sie faehrt, mit demselben Modell und
/// derselben Lage wie <c>StadtFlaeche.AutoLagenRechnen</c> (bitgleich); V2 Stufe Niedrig zeigt nur jedes zweite Auto, Busse nie hier
/// (Teil P3-B); V3 ab dem Abstand der Stufe die Fernformen; V4 die Ampellichter wechseln mit der Fahrzeit wie in der App (jede Gruppe geht
/// in einem Umlauf an und aus); V5 zu den Festzeiten laufen die Gestalten statt der Autos, Satz nach der Spieluhr, Lagen und Schrittbild
/// wie <see cref="FestVerkehr.Lagen"/>; V6 je Bild keine neuen Objekte. Stadt 1 Fassung 6.
/// </summary>
public sealed class GodotP3VerkehrTests
{
    private static GrafikBibliothek Grafik => SpielGrafikTests.Bibliothek.Value;

    private static readonly Lazy<StadtSzene> Halloween = new(() => SzeneMitFest(Festzeit.Halloween, Jahreszeit.Herbst));

    private static StadtSzene SzeneMitFest(string fest, Jahreszeit j)
    {
        Bahnuebergang.NeuFuerTests = true;
        try
        {
            var f = AktiveFassung.LadenNummer(p => File.Exists(Path.Combine(Pfade.Wurzel, p)) ? File.ReadAllBytes(Path.Combine(Pfade.Wurzel, p)) : null, 6);
            return StadtSzene.Bauen(f.StadtFuer(f.MitKarte(SpielInhaltTests.Inhalt)), null, Grafik, fest, FestDekoTests.Daten.Value, j);
        }
        finally
        {
            Bahnuebergang.NeuFuerTests = null;
        }
    }

    /// <summary>Lage eines Autos wie die App (StadtFlaeche.AutoLagenRechnen): Modell der Zeichnung, Anker, Massstab, Ort, Blick.</summary>
    private static Matrix4x4 AppLage(Verkehr.Auto a)
    {
        var am = Grafik.Modell(Fahrzeugmodelle.Zeichnen(a.Modell))!;
        var (ort, richtung) = (a.Lage(a.Weg).Ort, a.Blick(a.Weg));
        var anker = new Vector3((am.Min.X + am.Max.X) / 2, am.Min.Y, (am.Min.Z + am.Max.Z) / 2);
        return StadtSzene.Lage(am, anker, new Vector3(StadtSzene.Meter * 1.1f), new Vector3(ort.X, StadtSzene.Hoehe.Strasse, ort.Y), richtung);
    }

    private static int[] Bits(Matrix4x4 m) =>
        [.. new[] { m.M11, m.M12, m.M13, m.M14, m.M21, m.M22, m.M23, m.M24, m.M31, m.M32, m.M33, m.M34, m.M41, m.M42, m.M43, m.M44 }.Select(BitConverter.SingleToInt32Bits)];

    /// <summary>Alle gezeigten Lagen der Ansicht, je Gruppe nach Name (Modell bzw. Gestalt und Schrittbild).</summary>
    private static List<(string Name, int[] Lage)> Gezeigt(VerkehrAnsicht a) =>
        [.. a.Eintraege.SelectMany(e => e.Lagen.Take(e.Anzahl).Select(m => (e.Name, Bits(m))))];

    [Fact]
    public void V1_Gleichlauf_AutosWieDieAppNachNSchritten()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var zufall = new Random(11);
        foreach (var bild in (double[])[1.0 / 30, 1.0 / 144, -1])
        {
            var takt = new BewegtTakt(szene, null);
            var ansicht = VerkehrAnsicht.Bauen(szene, FestVerkehr.Satz.Autos, Grafik, false, takt.Verkehr);
            var engine = Verkehr.Fuer(szene);
            for (var zeit = 0.0; zeit < 40;)
            {
                var dt = bild > 0 ? bild : 0.002 + (zufall.NextDouble() * 0.1);
                var vorher = takt.Schritte;
                takt.Weiter(dt, 12f, 9f, draussen: true);
                for (var s = vorher; s < takt.Schritte; s++)
                {
                    engine.Schranken!.Weiter(BewegtTakt.Schritt, null);
                    engine.Weiter(BewegtTakt.Schritt, 12f, 9f);
                }
                zeit += dt;
            }
            ansicht.LagenSetzen(fern: false);
            // erwartet: die Engine allein, gezeichnet wie die App (ohne Busse; die zeichnet P3-B)
            var soll = engine.Autos.Where(a => a.Nummer < Buslinie.ErsteNummer).Select(a => ("auto:" + a.Modell, Bits(AppLage(a))))
                .OrderBy(p => p.Item1, StringComparer.Ordinal).ThenBy(p => string.Join(",", p.Item2), StringComparer.Ordinal).ToList();
            var ist = Gezeigt(ansicht).OrderBy(p => p.Name, StringComparer.Ordinal).ThenBy(p => string.Join(",", p.Lage), StringComparer.Ordinal).ToList();
            Assert.True(soll.Count >= 4, $"nur {soll.Count} Autos");
            Assert.Equal(soll.Select(p => p.Item1), ist.Select(p => p.Name));
            Assert.Equal(soll.Select(p => p.Item2), ist.Select(p => p.Lage));
            // Fehlerart: eine andere Schrittzahl gibt andere Lagen (der Vergleich erkennt eine Verschiebung)
            engine.Weiter(BewegtTakt.Schritt, 12f, 9f);
            Assert.NotEqual(engine.Autos.Where(a => a.Nummer < Buslinie.ErsteNummer).Select(a => Bits(AppLage(a))).SelectMany(b => b),
                takt.Verkehr.Autos.Where(a => a.Nummer < Buslinie.ErsteNummer).Select(a => Bits(AppLage(a))).SelectMany(b => b));
        }
    }

    [Fact]
    public void V2_Niedrig_NurJedesZweiteAuto_BusseNie()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var v = Verkehr.Fuer(szene);
        Assert.Contains(v.Autos, a => a.Nummer >= Buslinie.ErsteNummer);
        var halb = VerkehrAnsicht.Bauen(szene, FestVerkehr.Satz.Autos, Grafik, true, v);
        var alle = VerkehrAnsicht.Bauen(szene, FestVerkehr.Satz.Autos, Grafik, false, v);
        halb.LagenSetzen(false);
        alle.LagenSetzen(false);
        // wie FestVerkehr.Gezeigt (App): Stelle 0, 2, 4, ... bzw. alle, jeweils ohne Busse
        var sollHalb = FestVerkehr.Gezeigt(v, true).Where(a => a.Nummer < Buslinie.ErsteNummer).Select(a => Bits(AppLage(a))).OrderBy(b => string.Join(",", b)).ToList();
        var sollAlle = FestVerkehr.Gezeigt(v, false).Where(a => a.Nummer < Buslinie.ErsteNummer).Select(a => Bits(AppLage(a))).OrderBy(b => string.Join(",", b)).ToList();
        Assert.Equal(sollHalb, Gezeigt(halb).Select(p => p.Lage).OrderBy(b => string.Join(",", b)));
        Assert.Equal(sollAlle, Gezeigt(alle).Select(p => p.Lage).OrderBy(b => string.Join(",", b)));
        // Gegenprobe: halb zeigt wirklich weniger, und keine Gruppe traegt einen Bus
        Assert.True(sollHalb.Count < sollAlle.Count);
        Assert.DoesNotContain(alle.Eintraege, e => e.Name.Contains(Buslinie.Modell, StringComparison.Ordinal));
        Assert.Equal(Grafikstufen.Niedrig, VerkehrAnsicht.Werte("niedrig"));
        Assert.Equal(Grafikstufen.Hoch, VerkehrAnsicht.Werte("hoch"));
        Assert.Equal(Grafikstufen.Mittel, VerkehrAnsicht.Werte("mittel"));
        Assert.Equal(Grafikstufen.Mittel, VerkehrAnsicht.Werte(null));
    }

    /// <summary>
    /// A 1.58.3 (Sammelliste 581, Nico: Weihnachtsmann hat Geschenke verloren): bei JEDER Stufe zeigt der Godot-Teil (Gruppen der
    /// <see cref="VerkehrAnsicht"/>) und die App (<see cref="FestVerkehr.FahrzeugNetze"/>) alle Teile jedes Fest-Satzes, gezaehlt
    /// je Deko-Modell (Art, beim Weihnachtszug je Geschenk-Modell an seiner Netzgroesse). Gegenprobe: die alte Regel "jede zweite"
    /// (bis A 1.58.2 bei Niedrig) faellt in derselben Zaehlung durch (Weihnachten: Mann und ein Geschenk).
    /// </summary>
    [Fact]
    public void V6_Festgestalten_AlleTeile_JedeStufe()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        foreach (var satz in (FestVerkehr.Satz[])[FestVerkehr.Satz.Halloween, FestVerkehr.Satz.Weihnachten, FestVerkehr.Satz.Ostern])
        {
            var gestalten = FestVerkehr.Gestalten(Grafik, satz);
            var verkehr = FestVerkehr.VerkehrFuer(szene, satz);
            // Soll: je Deko-Modell (Art + Groesse des ersten Bilds: Dreiecke und Hoehe) so viele, wie der Satz Plaetze hat
            static string Modell(FestVerkehr.Gestalt g) => g.Platz.Art + "/" + Groesse(g.Bilder[0]);
            var soll = gestalten.GroupBy(Modell).ToDictionary(g => g.Key, g => g.Count());
            Assert.Equal(FestVerkehr.Plaetze(satz).Count, soll.Values.Sum());
            if (satz == FestVerkehr.Satz.Weihnachten)
            {
                // ein Mann und drei verschiedene Geschenke (rot, gruen, gelb)
                Assert.Equal(1, soll.Where(k => k.Key.StartsWith("mann/", StringComparison.Ordinal)).Sum(k => k.Value));
                Assert.Equal(3, soll.Count(k => k.Key.StartsWith("geschenk/", StringComparison.Ordinal)));
            }
            foreach (var stufe in (string[])["niedrig", "mittel", "hoch"])
            {
                var halb = VerkehrAnsicht.Werte(stufe).AutosHalb;
                // Godot: je Gestalt eine Gruppe je Schrittbild ("fest:<i>:<art>:<bild>") und eine Fernform
                var godot = VerkehrAnsicht.Bauen(szene, satz, Grafik, halb, verkehr).Eintraege
                    .Where(e => !e.Fern && e.Name.EndsWith(":0", StringComparison.Ordinal))
                    .GroupBy(e => e.Name.Split(':')[2] + "/" + Groesse(e.Netz)).ToDictionary(g => g.Key, g => g.Count());
                Assert.Equal(soll.OrderBy(k => k.Key), godot.OrderBy(k => k.Key));
                // App: die Netze des einen Aufrufs (fern: je Gestalt eine Fernform)
                Assert.Equal(gestalten.Count, FestVerkehr.FahrzeugNetze(verkehr, gestalten, Grafik, true, LeuteAnsicht.AutosHoechstens, halb).Count);
                Assert.Equal(gestalten.Sum(g => g.Bilder.Count), FestVerkehr.FahrzeugNetze(verkehr, gestalten, Grafik, false, LeuteAnsicht.AutosHoechstens, halb).Count);
            }
            // Gegenprobe: die alte Regel (jede zweite) zeigt nicht alle Teile; Weihnachten nur Mann und ein Geschenk
            var alt = gestalten.Where((_, i) => i % 2 == 0).GroupBy(Modell).ToDictionary(g => g.Key, g => g.Count());
            Assert.NotEqual(soll.Values.Sum(), alt.Values.Sum());
            if (satz == FestVerkehr.Satz.Weihnachten)
            {
                Assert.Equal(2, alt.Values.Sum());
                Assert.Equal(1, alt.Count(k => k.Key.StartsWith("geschenk/", StringComparison.Ordinal)));
            }
        }
    }

    /// <summary>Dreiecke und Hoehe eines Netzes (unterscheidet die drei Geschenke: gleiche Form, verschieden gross).</summary>
    private static string Groesse(Netz n)
    {
        var hoch = 0f;
        for (var i = 1; i < n.Ecken.Count; i += Netz.Zahlen)
        {
            hoch = MathF.Max(hoch, n.Ecken[i]);
        }
        return n.Indizes.Count + "/" + hoch.ToString("0.000", System.Globalization.CultureInfo.InvariantCulture);
    }

    [Fact]
    public void V3_Fernform_AbDemAbstandDerStufe()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var a = VerkehrAnsicht.Bauen(szene, FestVerkehr.Satz.Autos, Grafik, false, Verkehr.Fuer(szene));
        a.LagenSetzen(fern: true);
        var fern = a.Eintraege.Where(e => e.Anzahl > 0).ToList();
        Assert.NotEmpty(fern);
        Assert.All(fern, e => Assert.True(e.Fern));
        // die Fernform ist das Netz der Engine (zwei Kaesten), nicht das Modell
        Assert.All(fern, e => Assert.Equal(FestVerkehr.AutoNetz(Grafik, e.Name["auto:".Length..^":fern".Length], true).Indizes.Count, e.Netz.Indizes.Count));
        a.LagenSetzen(fern: false);
        Assert.All(a.Eintraege.Where(e => e.Anzahl > 0), e => Assert.False(e.Fern));
        // Regel der Stufe wie die App: Mittel ab 25, Niedrig ab 12, Hoch nie
        Assert.True(VerkehrAnsicht.Werte("mittel").Fern(25.5f) && !VerkehrAnsicht.Werte("mittel").Fern(24f));
        Assert.True(VerkehrAnsicht.Werte("niedrig").Fern(13f));
        Assert.False(VerkehrAnsicht.Werte("hoch").Fern(Kamera.AbstandMax));
    }

    [Fact]
    public void V4_Ampellichter_WechselnMitDerFahrzeit()
    {
        Assert.Equal(3, VerkehrAnsicht.AmpelGruppe("ampel:3", 4));
        Assert.Equal(-1, VerkehrAnsicht.AmpelGruppe("ampel:3", 5));
        Assert.Equal(-1, VerkehrAnsicht.AmpelGruppe("ampel:9", 4));
        Assert.Equal(-1, VerkehrAnsicht.AmpelGruppe("instanz:x", 4));
        // Stadt 1 Fassung 6 hat keine Ampel (Paket-Staedte koennen welche haben); der Takt der Lichter haengt nur an der Fahrzeit
        var szene = SchrankenTests.SzeneNeu.Value;
        Assert.Empty(szene.Ampeln);
        var takt = new BewegtTakt(szene, null);
        var an = new bool[Ampeln.Gruppen];
        var aus = new bool[Ampeln.Gruppen];
        // ein ganzer Umlauf plus Grenze (Lehre 329): jede Gruppe ist einmal an und einmal aus, immer genau wie die App (Fahrzeit des Verkehrs)
        for (var i = 0; i < 60 * 150; i++)
        {
            takt.Weiter(1.0 / 60, -100f, -100f, true);
            for (var g = 0; g < Ampeln.Gruppen; g++)
            {
                var ja = VerkehrAnsicht.AmpelAn(g, takt.Verkehr);
                Assert.Equal(Ampeln.GruppeAn(g, takt.Verkehr.Zeit), ja);
                an[g] |= ja;
                aus[g] |= !ja;
            }
        }
        Assert.All(an, Assert.True);
        Assert.All(aus, Assert.True);
    }

    [Fact]
    public void V5_Festzeit_GestaltenStattAutos_NachDerSpieluhr()
    {
        var szene = Halloween.Value;
        var ab = Tageslicht.DaemmerungAb(Jahreszeit.Herbst);
        Assert.Equal(FestVerkehr.Satz.Autos, VerkehrAnsicht.SatzFuer(szene, ab - 1));
        Assert.Equal(FestVerkehr.Satz.Halloween, VerkehrAnsicht.SatzFuer(szene, ab));
        foreach (var halb in (bool[])[false, true])
        {
            var a = VerkehrAnsicht.Bauen(szene, FestVerkehr.Satz.Halloween, Grafik, halb);
            Assert.Equal(FestVerkehr.Satz.Halloween, a.Satz);
            Assert.DoesNotContain(a.Eintraege, e => e.Name.StartsWith("auto:", StringComparison.Ordinal));
            var takt = new BewegtTakt(szene, null, a.Verkehr);
            for (var i = 0; i < 60 * 30; i++)
            {
                takt.Weiter(1.0 / 60, -100f, -100f, true);
            }
            foreach (var fern in (bool[])[false, true])
            {
                a.LagenSetzen(fern);
                // erwartet: FestVerkehr.Lagen der App mit den gezeigten Gestalten (versteckte Bilder liegen bei -1000)
                var gestalten = FestVerkehr.Gezeigt(FestVerkehr.Gestalten(Grafik, FestVerkehr.Satz.Halloween), halb);
                var lagen = new Matrix4x4[64];
                var n = FestVerkehr.Lagen(gestalten, a.Verkehr, fern, lagen);
                var soll = lagen.Take(n).Where(m => m.M42 > -500).Select(Bits).ToList();
                var ist = Gezeigt(a);
                Assert.Equal(soll.Count, ist.Count);
                Assert.Equal(soll.Select(b => string.Join(",", b)).Order(StringComparer.Ordinal), ist.Select(p => string.Join(",", p.Lage)).Order(StringComparer.Ordinal));
                // A 1.58.3 (Sammelliste 581): Festgestalten nie halbiert, auch bei Niedrig alle sechs
                Assert.Equal(6, ist.Count);
                Assert.All(ist, p => Assert.Equal(fern, p.Name.EndsWith(":fern", StringComparison.Ordinal)));
            }
        }
        // Stadt 1 faehrt Rundwege: die App tauscht den Satz dort sofort (kein FestUebergang), Godot genauso
        Assert.True(Verkehr.Fuer(SchrankenTests.SzeneNeu.Value).Rundweg);
        Assert.True(FestVerkehrDer(szene).Rundweg);
        // Wechsel des Satzes: die Schranken behalten ihre Stellung (ein Zug faehrt gerade durch)
        var takt2 = new BewegtTakt(szene, null);
        var bahn = szene.Zug!;
        for (var s = 0; s < 60 * 120 && !takt2.Verkehr.Schranken!.Stellen.Any(st => st.Zu > 0.5f); s++)
        {
            takt2.Verkehr.Schranken!.Weiter(BewegtTakt.Schritt, bahn.Durchzug(s * BewegtTakt.Schritt));
        }
        var zu = takt2.Verkehr.Schranken!.Stellen.Select(st => st.Zu).ToList();
        Assert.Contains(zu, z => z > 0);
        var neuV = FestVerkehrDer(szene);
        Assert.NotSame(takt2.Verkehr.Schranken, neuV.Schranken);
        VerkehrAnsicht.SchrankenUebernehmen(takt2.Verkehr, neuV);
        Assert.Same(takt2.Verkehr.Schranken, neuV.Schranken);
        Assert.Equal(zu, neuV.Schranken!.Stellen.Select(st => st.Zu));
        // Gegenprobe: ohne Uebernahme stuende die Schranke offen
        Assert.All(FestVerkehrDer(szene).Schranken!.Stellen, st => Assert.Equal(0f, st.Zu));
        // Gegenprobe: tags fahren Autos (keine Gestalt-Gruppe)
        var tag = VerkehrAnsicht.Bauen(szene, VerkehrAnsicht.SatzFuer(szene, ab - 1), Grafik, false);
        Assert.All(tag.Eintraege, e => Assert.StartsWith("auto:", e.Name, StringComparison.Ordinal));
    }

    private static Verkehr FestVerkehrDer(StadtSzene szene) => FestVerkehr.VerkehrFuer(szene, FestVerkehr.Satz.Halloween);

    [Fact]
    public void V6_JeBild_KeineNeuenObjekte()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var takt = new BewegtTakt(szene, null);
        var autos = VerkehrAnsicht.Bauen(szene, FestVerkehr.Satz.Autos, Grafik, false, takt.Verkehr);
        var fest = VerkehrAnsicht.Bauen(Halloween.Value, FestVerkehr.Satz.Halloween, Grafik, false);
        for (var i = 0; i < 600; i++)
        {
            takt.Weiter(1.0 / 60, 30f, 30f, true);
            autos.LagenSetzen(i % 2 == 0);
            fest.LagenSetzen(i % 2 == 0);
            _ = VerkehrAnsicht.AmpelAn(i % Ampeln.Gruppen, takt.Verkehr);
        }
        var vor = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 6000; i++)
        {
            autos.LagenSetzen(i % 2 == 0);
            fest.LagenSetzen(i % 2 == 0);
            _ = VerkehrAnsicht.AmpelAn(i % Ampeln.Gruppen, takt.Verkehr);
        }
        var neu = GC.GetAllocatedBytesForCurrentThread() - vor;
        Assert.True(neu < 512, $"{neu} Byte in 6000 Bildern");
    }
    /// <summary>NUR PROBE-ZWEIG (nie mergen): wo entstehen die Bytes in V6_JeBild_KeineNeuenObjekte unter Windows?</summary>
    [Fact]
    public void Probe_V6_Bytes_JeAufruf()
    {
        var szene = SchrankenTests.SzeneNeu.Value;
        var takt = new BewegtTakt(szene, null);
        var autos = VerkehrAnsicht.Bauen(szene, FestVerkehr.Satz.Autos, Grafik, false, takt.Verkehr);
        var fest = VerkehrAnsicht.Bauen(Halloween.Value, FestVerkehr.Satz.Halloween, Grafik, false);
        for (var i = 0; i < 600; i++)
        {
            takt.Weiter(1.0 / 60, 30f, 30f, true);
            autos.LagenSetzen(i % 2 == 0);
            fest.LagenSetzen(i % 2 == 0);
            _ = VerkehrAnsicht.AmpelAn(i % Ampeln.Gruppen, takt.Verkehr);
        }
        var bild = new int[64];
        var wo = new int[64];
        var bytes = new long[64];
        var n = 0;
        var gesamtVor = GC.GetAllocatedBytesForCurrentThread();
        for (var i = 0; i < 6000; i++)
        {
            var a = GC.GetAllocatedBytesForCurrentThread();
            autos.LagenSetzen(i % 2 == 0);
            var b = GC.GetAllocatedBytesForCurrentThread();
            fest.LagenSetzen(i % 2 == 0);
            var c = GC.GetAllocatedBytesForCurrentThread();
            _ = VerkehrAnsicht.AmpelAn(i % Ampeln.Gruppen, takt.Verkehr);
            var d = GC.GetAllocatedBytesForCurrentThread();
            if (n < 60 && b > a) { bild[n] = i; wo[n] = 1; bytes[n++] = b - a; }
            if (n < 60 && c > b) { bild[n] = i; wo[n] = 2; bytes[n++] = c - b; }
            if (n < 60 && d > c) { bild[n] = i; wo[n] = 3; bytes[n++] = d - c; }
        }
        var gesamt = GC.GetAllocatedBytesForCurrentThread() - gesamtVor;
        var text = string.Join("; ", Enumerable.Range(0, n).Select(k => $"Bild {bild[k]} {(wo[k] == 1 ? "autos" : wo[k] == 2 ? "fest" : "ampel")} {bytes[k]} B"));
        Assert.Fail($"PROBE gesamt {gesamt} B, Stellen {n}: {text}; OS {Environment.OSVersion}, CPU {Environment.ProcessorCount}");
    }
}
