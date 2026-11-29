using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Xunit;
using Knopf = Lernplattform.Core.Spiel.KnopfAnordnung.Knopf;
using Platz = Lernplattform.Core.Spiel.KnopfAnordnung.Platz;

namespace Lernplattform.Tests;

/// <summary>
/// Welle A 1.23.0 (Sammelliste 481, Weisungen P12-475/P12-476, Nico 1a bis 5a, Z1/Z2): die Sticks sind als Vorgabe fest sichtbar
/// (N1), im Anordnen verschiebbar und 50 bis 150 % gross wie die Knoepfe (N2), jeder Knopf und Stick laesst sich aus- und
/// einblenden (N3), ein ausgeblendeter Stick erscheint wie bisher unter dem Daumen (N4), ausgeblendet gilt hoch und quer
/// zusammen und gibt seinen Platz frei (N5, E1 P12-300), der Hinweis im Anordnen liegt nie ueber einem Knopf (Z2). Jede Regel
/// mit Gegenprobe. Die Oberflaeche (Text im Knopf Z1, Leiste, Schalter in den Optionen) prueft der Start-Test.
/// </summary>
public sealed class JoysticksTests
{
    private static readonly IReadOnlySet<Knopf> Keiner = new HashSet<Knopf>();

    private static readonly IReadOnlySet<Knopf> SticksAus = new HashSet<Knopf> { Knopf.StickLinks, Knopf.StickRechts };

    [Fact]
    public void N1_Standard_mit_beiden_Sticks_sichtbar_in_ihrer_Haelfte_unten_und_erlaubt()
    {
        foreach (var (name, b) in KnopfAnordnungTests.Bereiche)
        {
            var s = KnopfAnordnung.Standard(b);
            Assert.True(s.ContainsKey(Knopf.StickLinks) && s.ContainsKey(Knopf.StickRechts), name);
            Assert.Equal((KnopfAnordnung.Fehler.Keiner, (Knopf?)null), KnopfAnordnung.Pruefen(s, b, aus: Keiner));
            Assert.True(s[Knopf.StickLinks].X < b.Breite / 2, $"{name}: linker Stick nicht links");
            Assert.True(s[Knopf.StickRechts].X > b.Breite / 2, $"{name}: rechter Stick nicht rechts");
            // Groesse 100 % = der heutige Stick (Radius wie Sticks.Lage)
            var r = Math.Min(Sticks.Radius, Math.Min(b.FreiHoehe / 2, b.Breite / 4));
            Assert.Equal(2 * r, KnopfAnordnung.Durchmesser(Knopf.StickLinks, b, 100), 9);
            Assert.Equal(3 * r, KnopfAnordnung.Durchmesser(Knopf.StickRechts, b, 150), 9);
            // die sechs Knoepfe bleiben genau an ihrem Standard (A 1.8.0)
            var h = HaltungKnopf.Lage(b)!.Value;
            Assert.Equal((h.Springen.X, h.Springen.Y), (s[Knopf.Springen].X, s[Knopf.Springen].Y));
            Assert.True(KnopfAnordnung.IstStandard(s, b), name);
        }
        // auf dem Handy quer (Entwurfsbilder) liegen die Sticks da, wo der Stick unter dem Daumen in der Ecke erschien, nur um den
        // Rand zum Bildrand (4 Punkte, Schutzregel wie bei jedem Knopf) nach innen
        var g = KnopfAnordnungTests.Bereiche.Single(e => e.Name == "S24 quer").B;
        var sg = KnopfAnordnung.Standard(g);
        var frei = g with { Sperre = default, SperreLinks = default, SperreTelefon = default, Flaechen = default };
        var ecke = Sticks.Lage(0, g.Hoehe, Sticks.Seite.Links, frei with { SperreTelefon = HandlungKnopf.TelefonSperre(frei) });
        Assert.Equal((ecke.X + KnopfAnordnung.RandBild, ecke.Y), (sg[Knopf.StickLinks].X, sg[Knopf.StickLinks].Y));
    }

    [Fact]
    public void N1_Fester_Stick_greift_nur_auf_dem_Ring_daneben_bleibt_Antippen()
    {
        var b = new Sticks.Bereich(915, 412, 64, 60, 367, 547) { FestLinks = (64, 344, 60), FestRechts = (700, 344, 60) };
        var sticks = new Sticks();
        // Daumen im Ring (und im schmalen Rand) greift den Stick
        Assert.Equal(Sticks.Seite.Links, Sticks.SeiteFuer(64 + 60 + Sticks.FestRand - 1, 344, b));
        Assert.True(sticks.Druecken(1, 90, 344, b));
        var st = sticks.Bewegen(1, 90 + Sticks.AnfangAb + 1, 344);
        Assert.NotNull(st);
        // der Ring bleibt an seinem Platz, der Ausschlag zaehlt ab seiner Mitte
        Assert.Equal((64.0, 344.0, 60.0), (st!.MitteX, st.MitteY, st.Groesse));
        Assert.True(st.Eingabe.Seit > 0);
        Assert.True(sticks.Loslassen(1));
        // ein kurzer Tipp auf den Ring ist kein Antippen
        Assert.True(sticks.Druecken(2, 64, 344, b));
        Assert.True(sticks.Loslassen(2));
        // daneben (gleiche Haelfte unten) entsteht kein Stick: dort bleibt Antippen (Nico 1a)
        Assert.Null(Sticks.SeiteFuer(260, 360, b));
        Assert.False(sticks.Druecken(3, 260, 360, b));
        Assert.Null(Sticks.SeiteFuer(64 + 60 + Sticks.FestRand + 2, 344, b));
        // Gegenprobe: ohne festen Stick (ausgeblendet) erscheint er wie bisher unter dem Daumen (N4)
        var ohne = b with { FestLinks = null };
        Assert.Equal(Sticks.Seite.Links, Sticks.SeiteFuer(260, 360, ohne));
        Assert.True(sticks.Druecken(4, 260, 360, ohne));
        var unter = sticks.Bewegen(4, 260 + Sticks.AnfangAb + 1, 360);
        Assert.NotNull(unter);
        Assert.NotEqual(64.0, unter!.MitteX);
        Assert.True(sticks.Loslassen(4));
        // ein fester Stick darf auch in der anderen Haelfte stehen (Nico 2a): sein Ring zaehlt, nicht die Haelfte
        var getauscht = b with { FestLinks = (600, 200, 60), FestRechts = (800, 344, 60) };
        Assert.Equal(Sticks.Seite.Links, Sticks.SeiteFuer(600, 200, getauscht));
    }

    [Fact]
    public void N2_Sticks_verschiebbar_ueberall_hin_mit_Groesse_und_Schutzregeln()
    {
        foreach (var name in new[] { "Handy quer", "Tablet quer", "S24 quer", "Tablet hoch" })
        {
            var b = KnopfAnordnungTests.Bereiche.Single(e => e.Name == name).B;
            var s = KnopfAnordnung.Standard(b);
            // ueberall, wo Platz ist (Nico 2a): der linke Stick in die rechte Haelfte, mitten ins Bild
            var mitte = new Platz(b.Breite * 0.6, b.Oben + ((b.Hoehe - b.Oben) * 0.4), 100);
            var p = KnopfAnordnung.NaechsteErlaubte(s, Knopf.StickLinks, mitte, b, aus: Keiner);
            Assert.NotNull(p);
            var neu = new Dictionary<Knopf, Platz>(s) { [Knopf.StickLinks] = p!.Value };
            Assert.Equal(KnopfAnordnung.Fehler.Keiner, KnopfAnordnung.Pruefen(neu, b, aus: Keiner).Fehler);
            // Groesse 150 % an einer freien Stelle, 50 % geht immer
            var klein = s[Knopf.StickRechts] with { Prozent = 50 };
            Assert.Equal(KnopfAnordnung.Fehler.Keiner, KnopfAnordnung.PruefenEiner(s, Knopf.StickRechts, klein, b, aus: Keiner));
            // Gegenproben: auf einem Knopf = ueberlappt, ueber den Rand = aussen, auf der Leiste = Leiste
            Assert.Equal(KnopfAnordnung.Fehler.Ueberlappt, KnopfAnordnung.PruefenEiner(s, Knopf.StickLinks, s[Knopf.Ich], b, aus: Keiner));
            Assert.Equal(KnopfAnordnung.Fehler.Aussen, KnopfAnordnung.PruefenEiner(s, Knopf.StickLinks, s[Knopf.StickLinks] with { X = 10 }, b, aus: Keiner));
            var leiste = KnopfAnordnung.Leiste(b);
            if (leiste.X2 > leiste.X1)
            {
                var auf = new Platz((leiste.X1 + leiste.X2) / 2, b.Hoehe - b.Unten - 50, 100);
                var fehler = KnopfAnordnung.PruefenEiner(s, Knopf.StickLinks, auf, b, aus: Keiner);
                Assert.True(fehler is KnopfAnordnung.Fehler.Leiste or KnopfAnordnung.Fehler.Aussen, $"{name}: {fehler}");
            }
        }
    }

    [Fact]
    public void N2_Speichern_Lesen_mit_Sticks_und_alte_Datei_ohne_Sticks_bleibt_gueltig()
    {
        var b = KnopfAnordnungTests.Bereiche[0].B;
        var s = KnopfAnordnung.Standard(b);
        var eigen = new Dictionary<Knopf, Platz>(s);
        eigen[Knopf.StickLinks] = KnopfAnordnung.NaechsteErlaubte(s, Knopf.StickLinks, s[Knopf.StickLinks] with { X = s[Knopf.StickLinks].X + 120, Y = s[Knopf.StickLinks].Y - 20, Prozent = 120 }, b, aus: Keiner)!.Value;
        var gemerkt = KnopfAnordnung.MitSticks.ToDictionary(k => k, k => KnopfAnordnung.Merken(eigen[k], b));
        var werte = new JsonObject();
        KnopfAnordnung.Wert(werte, "quer", gemerkt);
        Assert.Contains("\"stick_links\"", werte.ToJsonString());
        Assert.Contains("\"stick_rechts\"", werte.ToJsonString());
        var gelesen = KnopfAnordnung.Lesen(JsonNode.Parse(werte.ToJsonString())!.AsObject());
        var w = KnopfAnordnung.Einpassen(gelesen["quer"], b, default, out var passt)!;
        Assert.False(passt);
        Assert.Equal(120, w[Knopf.StickLinks].Prozent);
        Assert.True(Math.Abs(w[Knopf.StickLinks].X - eigen[Knopf.StickLinks].X) < 0.06);
        // alte Datei (bis A 1.22.1) kennt die Sticks nicht: gueltig, die Sticks kommen an ihren Standard-Platz (E1 P12-300)
        var alt = new JsonObject();
        KnopfAnordnung.Wert(alt, "quer", KnopfAnordnung.Alle.ToDictionary(k => k, k => KnopfAnordnung.Merken(s[k], b)));
        Assert.DoesNotContain("stick", alt.ToJsonString());
        var altGelesen = KnopfAnordnung.Lesen(alt);
        var wa = KnopfAnordnung.Einpassen(altGelesen["quer"], b, default, out var passtAlt)!;
        Assert.False(passtAlt);
        Assert.Equal((s[Knopf.StickLinks].X, s[Knopf.StickLinks].Y), (wa[Knopf.StickLinks].X, wa[Knopf.StickLinks].Y));
        Assert.Equal((s[Knopf.StickRechts].X, s[Knopf.StickRechts].Y), (wa[Knopf.StickRechts].X, wa[Knopf.StickRechts].Y));
        // Gegenprobe: fehlt ein Knopf (nicht ein Stick), gilt die Ausrichtung als kaputt (Standard)
        var ohneSpringen = KnopfAnordnung.Alle.Where(k => k != Knopf.Springen).ToDictionary(k => k, k => KnopfAnordnung.Merken(s[k], b));
        Assert.Null(KnopfAnordnung.Einpassen(ohneSpringen, b, default, out var passtKaputt));
        Assert.True(passtKaputt);
    }

    [Fact]
    public void N3_N5_Ausblenden_gespeichert_fuer_hoch_und_quer_und_gibt_den_Platz_frei()
    {
        var werte = new JsonObject { ["anderes"] = 1 };
        KnopfAnordnung.AusWert(werte, [Knopf.StickRechts, Knopf.Springen]);
        Assert.Equal("{\"anderes\":1,\"knoepfe_aus\":[\"springen\",\"stick_rechts\"]}", werte.ToJsonString());
        var aus = KnopfAnordnung.AusLesen(JsonNode.Parse(werte.ToJsonString())!.AsObject());
        Assert.Equal(new HashSet<Knopf> { Knopf.Springen, Knopf.StickRechts }, aus.ToHashSet());
        // jeder der sechs Knoepfe und jeder Stick einzeln
        foreach (var k in KnopfAnordnung.MitSticks)
        {
            var w = new JsonObject();
            KnopfAnordnung.AusWert(w, [k]);
            Assert.Equal([k], KnopfAnordnung.AusLesen(w));
        }
        // leer = Schluessel weg; unbekannte und kaputte Eintraege zaehlen nicht (der Knopf bleibt sichtbar, nie ein Absturz)
        KnopfAnordnung.AusWert(werte, []);
        Assert.Equal("{\"anderes\":1}", werte.ToJsonString());
        Assert.Equal([Knopf.Ich], KnopfAnordnung.AusLesen(JsonNode.Parse("{\"knoepfe_aus\":[\"ich\",\"xx\",5,null,{\"a\":1}]}")!.AsObject()));
        Assert.Empty(KnopfAnordnung.AusLesen(JsonNode.Parse("{\"knoepfe_aus\":\"springen\"}")!.AsObject()));
        // eine Liste fuer hoch und quer (Nico 5a): wirkt in beiden Ausrichtungen
        using (KnopfAnordnung.FuerTests(null, aus: new HashSet<Knopf> { Knopf.Springen }))
        {
            foreach (var b in new[] { KnopfAnordnungTests.Bereiche[0].B, KnopfAnordnungTests.Bereiche[1].B })
            {
                var sicht = KnopfAnordnung.Sichtbare(KnopfAnordnung.Standard(b));
                Assert.False(sicht.ContainsKey(Knopf.Springen));
                Assert.Equal(7, sicht.Count);
            }
            Assert.True(KnopfAnordnung.KnopfAusgeblendet());
        }
        // ein ausgeblendeter Knopf gibt seinen Platz frei (E1 P12-300): ein anderer darf dorthin
        var q = KnopfAnordnungTests.Bereiche[0].B;
        var s = KnopfAnordnung.Standard(q);
        var springenAus = new HashSet<Knopf> { Knopf.Springen };
        Assert.Equal(KnopfAnordnung.Fehler.Keiner, KnopfAnordnung.PruefenEiner(s, Knopf.Knien, s[Knopf.Springen], q, aus: springenAus));
        // Gegenprobe: sichtbar ist derselbe Platz belegt
        Assert.Equal(KnopfAnordnung.Fehler.Ueberlappt, KnopfAnordnung.PruefenEiner(s, Knopf.Knien, s[Knopf.Springen], q, aus: Keiner));
        // beim Einblenden auf belegtem Platz: die naechste freie Stelle (nicht der belegte Platz)
        var belegt = new Dictionary<Knopf, Platz>(s) { [Knopf.Knien] = s[Knopf.Springen] };
        var zurueck = KnopfAnordnung.NaechsteErlaubte(belegt, Knopf.Springen, s[Knopf.Springen], q, ohneStick: false, aus: Keiner);
        Assert.NotNull(zurueck);
        Assert.NotEqual((s[Knopf.Springen].X, s[Knopf.Springen].Y), (zurueck!.Value.X, zurueck.Value.Y));
        Assert.Equal(KnopfAnordnung.Fehler.Keiner, KnopfAnordnung.Pruefen(new Dictionary<Knopf, Platz>(belegt) { [Knopf.Springen] = zurueck.Value }, q, aus: Keiner).Fehler);
    }

    [Fact]
    public void N4_Ausgeblendeter_Stick_braucht_Platz_unter_dem_Daumen_sichtbarer_nicht()
    {
        // rechts unten alles mit Knoepfen belegt (wie die Gegenprobe A3): mit sichtbarem rechten Stick (an anderer Stelle) erlaubt,
        // ist er ausgeblendet, fehlt der Platz fuer den Stick unter dem Daumen
        var b = KnopfAnordnungTests.Bereiche.Single(e => e.Name == "Windows Handy hoch").B;
        var turm = new Dictionary<Knopf, Platz>(KnopfAnordnung.Standard(b));
        var y = 68.0;
        double? vorher = null;
        foreach (var k in new[] { Knopf.Springen, Knopf.Knien, Knopf.Liegen, Knopf.Handlung, Knopf.Ich })
        {
            var t = KnopfAnordnung.Treffer(KnopfAnordnung.Durchmesser(k, b, 150)) / 2;
            y += vorher is { } v ? v + t + KnopfAnordnung.Luft : t;
            turm[k] = new Platz(288, y, 150);
            vorher = t;
        }
        var nurRechtsAus = new HashSet<Knopf> { Knopf.StickRechts };
        var nurLinksAus = new HashSet<Knopf> { Knopf.StickLinks };
        var sichtbar = KnopfAnordnung.Sichtbare(turm, SticksAus);
        Assert.Equal(KnopfAnordnung.Fehler.StickPlatz, KnopfAnordnung.Pruefen(turm, b, aus: SticksAus).Fehler);
        Assert.False(KnopfAnordnung.StickPlatzNoetig(sichtbar, b, Sticks.Seite.Rechts, SticksAus));
        // Gegenprobe: sichtbar (fest) braucht er keinen Platz unter dem Daumen
        Assert.True(KnopfAnordnung.StickPlatzNoetig(sichtbar, b, Sticks.Seite.Rechts, nurLinksAus));
        // die Sticks unter dem Daumen meiden auch den festen Stick der anderen Seite (Sperrflaeche), der ausgeblendete sperrt nichts
        var q = KnopfAnordnungTests.Bereiche[0].B;
        var s = KnopfAnordnung.Standard(q);
        Assert.Equal(7, KnopfAnordnung.Sperren(KnopfAnordnung.Sichtbare(s, nurRechtsAus), q).Alle.Count());
        Assert.Equal(6, KnopfAnordnung.Sperren(KnopfAnordnung.Sichtbare(s, SticksAus), q).Alle.Count());
        var links = s[Knopf.StickLinks];
        Assert.Contains(KnopfAnordnung.Sperren(KnopfAnordnung.Sichtbare(s, nurRechtsAus), q).Alle, f => f.X1 < links.X && links.X < f.X2 && f.Y1 < links.Y && links.Y < f.Y2);
    }

    [Fact]
    public void Z2_Hinweis_liegt_nie_ueber_einem_Knopf_und_nie_ueber_der_Leiste()
    {
        // Handy quer 915 x 412 bei 200 % (Entwurfsbild 05): Hinweis 600 x 90 mittig, Stick „Gehen“ links unten, Leiste bis 120
        IReadOnlyList<(double X, double Y, double W, double H)> ringe =
        [
            (0, 280, 132, 132),      // Stick zum Gehen mit Rand
            (780, 280, 135, 132),    // Springen
            (420, 120, 80, 80),      // ein Knopf mitten oben unter der Leiste
        ];
        static bool Deckt((double X, double Y, double W, double H) t, double x, double y, double w, double h) =>
            t.X < x + w && x < t.X + t.W && t.Y < y + h && y < t.Y + t.H;
        // Gegenprobe: an der Wunschstelle verdeckt er den mittleren Knopf; die alte Regel (nur senkrecht, nur die Texte
        // „Platz fuer den Stick“) bleibt dort liegen
        Assert.True(Deckt(ringe[2], 157, 130, 600, 90));
        Assert.Equal(130, KnopfAnordnung.HinweisOben(130, 128, 408, 157, 600, 90, []));
        var (x, y) = KnopfAnordnung.HinweisStelle(157, 130, 8, 128, 907, 408, 600, 90, ringe);
        Assert.DoesNotContain(ringe, t => Deckt(t, x, y, 600, 90));
        Assert.True(y >= 128, $"ueber der Leiste: {y}");
        Assert.True(x >= 8 && x + 600 <= 907, $"ausserhalb: {x}");
        // frei: die Wunschstelle bleibt; nie oberhalb der Leiste, auch wenn der Wunsch dort laege
        Assert.Equal((157.0, 220.0), KnopfAnordnung.HinweisStelle(157, 220, 8, 128, 907, 408, 600, 50, ringe));
        Assert.Equal(128, KnopfAnordnung.HinweisStelle(157, 60, 8, 128, 907, 408, 100, 30, []).Y);
        // keine freie Stelle: die mit der kleinsten verdeckten Flaeche (nie eine schlechtere als der Wunsch)
        IReadOnlyList<(double X, double Y, double W, double H)> voll = [(0, 0, 915, 412)];
        Assert.Equal((157.0, 130.0), KnopfAnordnung.HinweisStelle(157, 130, 8, 128, 907, 408, 600, 90, voll));
    }
}
