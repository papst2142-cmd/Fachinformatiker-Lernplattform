using System.Globalization;
using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Phase 2 Teil P2-C2 (Weisung GP-59, Uebergabe GP_P2-C2): Kopfzeile, Hinweiszeile, Ort-Handlungen und Spiel-Handy des
/// Godot-Spiels (<see cref="SpielHud"/>) zeigen dasselbe wie das alte Spiel und fuehren nur ueber den Kern aus. Abnahmesaetze
/// (Nicos Ziel „dieselbe Bedienung wie im alten Spiel, PC und Handy“):
/// (1) die Kopfzeile ist der Text des Kerns (Tag, Uhr), die Leistung nur mit der Option;
/// (2) die Hinweiszeile laeuft wie in der App (6 s ganz, dann blass der Titel, Tippen ganz/zu, gleiche Vorlesetexte);
/// (3) Taste F (PC) bzw. der runde Knopf (Handy) fuehrt kurz die Haupthandlung des Kerns aus, gehalten zeigt er die Auswahl aller
///     Handlungen in der Reihenfolge des Kerns; die Anzeige heisst „F: …“ nach der Tastenbelegung der Optionen;
/// (4) das Handy-Symbol zeigt die Zahl offener Auftraege des Kerns (nicht je Bild neu gerechnet), die Reiter heissen wie in der App;
/// (5) die Knoepfe liegen wie in der App (Handy ueber/neben dem linken Stick, PC unten links), nie auf der Kopfzeile.
/// </summary>
public sealed class GodotP2HudTests
{
    private static StadtSpiel AmAusgang()
    {
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        var innen = s.Innen!;
        s.Ansehen(innen, innen.StartX, innen.StartZ, 0f);
        return s;
    }

    private static SpielHud Pc(string? json = null) =>
        new(SpielHud.Optionen.Lesen(JsonNode.Parse(json ?? "{}")!.AsObject()), daumen: false);

    private static SpielHud Handy() => new(SpielHud.Optionen.Vorgabe, daumen: true);

    [Fact]
    public void Kopf_IstTextDesKerns_LeistungNurMitOption()
    {
        var s = AmAusgang();
        Assert.Equal([s.Kopfzeile], Pc().Kopf(s, (60, 1000, 20)));
        Assert.Matches(@"^Tag \d+ · \d\d:\d\d Uhr$", s.Kopfzeile);
        var mit = Pc("{\"" + Leistungsanzeige.Schluessel + "\":true}");
        Assert.Equal([s.Kopfzeile, Leistungsanzeige.Zeile(60, 1000, 20)], mit.Kopf(s, (60, 1000, 20)));
        // noch keine Sekunde gemessen: nur die Uhr
        Assert.Equal([s.Kopfzeile], mit.Kopf(s));
    }

    /// <summary>
    /// Weisung GP-60 Fund C2 (Vergleich mit der App): wie SpielSeite.Beschriften steht mit 3D immer die Probezeile
    /// „37 Bilder/s · OpenGL 4.0 · llvmpipe“ unter Tag und Uhr, vor der Leistungsanzeige; ohne Grafikname (noch kein Bild) nicht.
    /// </summary>
    [Fact]
    public void Kopf_ProbezeileWieApp_VorDerLeistung()
    {
        var s = AmAusgang();
        const string grafik = "Vulkan 1.3 · Mali-G57";
        Assert.Equal([s.Kopfzeile, "60 Bilder/s · " + grafik], Pc().Kopf(s, (60, 1000, 20), grafik));
        var mit = Pc("{\"" + Leistungsanzeige.Schluessel + "\":true}");
        Assert.Equal([s.Kopfzeile, "60 Bilder/s · " + grafik, Leistungsanzeige.Zeile(60, 1000, 20)], mit.Kopf(s, (60, 1000, 20), grafik));
        Assert.Equal([s.Kopfzeile], Pc().Kopf(s, null, grafik));
        Assert.Equal([s.Kopfzeile], Pc().Kopf(s, (60, 1000, 20), ""));
        // Text wie SpielProbeTexte.Bilder der App
        Assert.Equal(string.Format(System.Globalization.CultureInfo.InvariantCulture, SpielProbeTexte.Bilder, 37) + " · x", SpielHud.Probezeile(37, "x"));
    }

    /// <summary>Kurzname der Grafik wie GlKurz der App: Schnittstelle mit Haupt- und Nebennummer, Chip ohne Klammerteil.</summary>
    [Theory]
    [InlineData("opengl3", "4.5 (Core Profile) Mesa 25.0.7", "llvmpipe (LLVM 19.1.7, 256 bits)", "OpenGL 4.5 · llvmpipe")]
    [InlineData("vulkan", "1.3.255", "Mali-G57", "Vulkan 1.3 · Mali-G57")]
    [InlineData("opengl3_es", "OpenGL ES 3.2", "Adreno (TM) 610", "OpenGL ES · Adreno")]
    [InlineData("opengl3_es", "3.2 v1.r32", "Mali-G57 (r0p1)", "OpenGL ES 3.2 · Mali-G57")]
    [InlineData("d3d12", "12_0", "NVIDIA GeForce RTX 3060", "Direct3D 12 · NVIDIA GeForce RTX 3060")]
    [InlineData("metal", "3.1", "Apple M1", "Metal 3.1 · Apple M1")]
    [InlineData("vulkan", "", "", "Vulkan")]
    public void GrafikKurz_WieGlKurzDerApp(string treiber, string version, string chip, string erwartet) =>
        Assert.Equal(erwartet, SpielHud.GrafikKurz(treiber, version, chip));

    [Fact]
    public void Hinweis_LaeuftWieDieApp()
    {
        var s = AmAusgang();
        var hud = Pc();
        var text = hud.HinweisText;
        Assert.Equal("", text);
        Assert.True(hud.HinweisTakt(s, TimeSpan.Zero));
        Assert.Equal(SpielProbeTexte.Tafelzeile(s.Zeile, true), hud.HinweisText);
        var bild = hud.Hinweis;
        Assert.Equal(HinweisOben.Stufe.Voll, bild.Stufe);
        Assert.Equal(1, bild.Deckkraft);
        Assert.Equal("chevron_right", bild.Symbol);
        var (titel, _) = HinweisOben.Teile(hud.HinweisText);
        Assert.Equal(titel.Length > 0 ? titel : "", bild.Fett);
        Assert.EndsWith(HinweisOben.RestInEinerZeile(hud.HinweisText), bild.Rest, StringComparison.Ordinal);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, SpielProbeTexte.HinweisZeile, hud.HinweisText.Replace('\n', ' ')), bild.Vorlesen);
        // derselbe Text kommt nicht neu (kein zweites Vorlesen); nach 6 s nur der Titel, blass
        Assert.False(hud.HinweisTakt(s, TimeSpan.FromSeconds(5.9)));
        Assert.Equal(HinweisOben.Stufe.Voll, hud.Hinweis.Stufe);
        Assert.False(hud.HinweisTakt(s, HinweisOben.VollDauer));
        Assert.Equal(HinweisOben.Stufe.Titel, hud.Hinweis.Stufe);
        Assert.Equal(HinweisOben.TitelDeckkraft, hud.Hinweis.Deckkraft);
        Assert.Equal(HinweisOben.Kurz(hud.HinweisText), hud.Hinweis.Fett);
        // Tippen: ganzer Text, Symbol X, Vorlesetext „schließt“; noch einmal: Titel
        Assert.True(hud.HinweisTippen(s));
        Assert.Equal(HinweisOben.Stufe.Offen, hud.Hinweis.Stufe);
        Assert.Equal("close_rounded", hud.Hinweis.Symbol);
        Assert.Equal(HinweisOben.Teile(hud.HinweisText).Inhalt, hud.Hinweis.TextGanz);
        Assert.Equal(string.Format(CultureInfo.CurrentCulture, SpielProbeTexte.HinweisGanz, hud.HinweisText.Replace('\n', ' ')), hud.Hinweis.Vorlesen);
        Assert.True(hud.HinweisTippen(s));
        Assert.Equal(HinweisOben.Stufe.Titel, hud.Hinweis.Stufe);
    }

    [Fact]
    public void Hinweis_OhneAntippen_VersprichtKeinAntippen_WieDieApp()
    {
        var s = AmAusgang();
        var aus = Pc("{\"" + Gehbedienung.Schluessel + "\":false}");
        var gelesen = Gehbedienung.Lesen(JsonNode.Parse("{\"" + Gehbedienung.Schluessel + "\":false}")!.AsObject());
        Assert.Equal(SpielProbeTexte.Tafelzeile(s.Zeile, gelesen), aus.Tafelzeile(s));
        Assert.Equal(SpielProbeTexte.Tafelzeile(s.Zeile, true), Pc().Tafelzeile(s));
    }

    [Theory]
    [InlineData(1280, 180, true)]
    [InlineData(400, 180, false)]
    [InlineData(492, 188, true)]
    [InlineData(491, 188, false)]
    public void Hinweis_DanebenAbGleicherBreiteWieDieApp(double breite, double kopf, bool daneben)
    {
        // App: Platz = Breite - Kopf - 8 - (40 + 8) - 8 >= 240
        Assert.Equal(daneben, SpielHud.HinweisDaneben(breite, kopf));
        Assert.Equal(breite - kopf - 8 - 48 - 8 >= SpielHud.ObenDanebenAb, daneben);
    }

    [Fact]
    public void Handlung_PcAnzeige_NachTastenbelegung()
    {
        var s = AmAusgang();
        Assert.Equal(StadtSpiel.HandlungZurStadt, SpielHud.Haupt(s)?.Aktion);
        Assert.Equal("F: " + SpielProbeTexte.ZurStadt, Pc().FAnzeige(s));
        Assert.Equal(string.Format(CultureInfo.InvariantCulture, SpielProbeTexte.HandlungTaste, "G", SpielProbeTexte.ZurStadt),
            Pc("{\"tasten\":{\"handeln\":\"G\"}}").FAnzeige(s));
        // Handy: keine Anzeige, runder Knopf mit Symbol Tuer
        Assert.Null(Handy().FAnzeige(s));
        Assert.Equal("tuer", SpielHud.Symbol(SpielHud.Haupt(s)!.Value));
        Assert.True(Pc().IstHandeln("F"));
        Assert.True(Pc().IstHinweis("H"));
        Assert.False(Pc().IstHandeln("H"));
        Assert.False(Pc().IstHandeln(null));
    }

    [Fact]
    public void Handlung_Kurz_FuehrtHaupthandlungDesKernsAus()
    {
        var s = AmAusgang();
        var hud = Pc();
        hud.Druecken(TimeSpan.Zero);
        // die Wiederholung der Taste zaehlt nicht (Zeit bleibt die erste)
        hud.Druecken(TimeSpan.FromSeconds(0.2));
        Assert.False(hud.HaltenTakt(s, TimeSpan.FromSeconds(0.3)));
        Assert.Equal(SpielHud.Schritt.Haupthandlung, hud.Loslassen());
        Assert.True(hud.HaupthandlungAusfuehren(s));
        Assert.False(s.ImInnenraum);
        // draussen vor der Wohnung: „Hineingehen“
        Assert.Equal(StadtSpiel.HandlungBetreten, SpielHud.Haupt(s)?.Aktion);
        Assert.True(hud.HaupthandlungAusfuehren(s));
        Assert.True(s.ImInnenraum);
        // Loslassen ohne Druecken tut nichts
        Assert.Equal(SpielHud.Schritt.Nichts, hud.Loslassen());
    }

    [Fact]
    public void Handlung_Lang_ZeigtAuswahlAllerHandlungen_InReihenfolgeDesKerns()
    {
        var s = AmAusgang();
        var hud = Handy();
        hud.Druecken(TimeSpan.FromSeconds(10));
        Assert.False(hud.HaltenTakt(s, TimeSpan.FromSeconds(10 + HandlungKnopf.LangAb - 0.01)));
        Assert.True(hud.HaltenTakt(s, TimeSpan.FromSeconds(10 + HandlungKnopf.LangAb)));
        Assert.True(hud.AuswahlOffen);
        // nur einmal je Druck
        Assert.False(hud.HaltenTakt(s, TimeSpan.FromSeconds(20)));
        Assert.Equal(SpielHud.Schritt.Nichts, hud.Loslassen());
        Assert.True(hud.AuswahlOffen);
        Assert.Equal(s.Handlungen.Select(h => (h.Aktion, h.Name)).ToList(), SpielHud.AuswahlListe(s));
        Assert.Equal(SpielProbeTexte.HandlungAuswahl, SpielHud.AuswahlTitel);
        Assert.Equal(SpielProbeTexte.HandlungAuswahlSchliessen, SpielHud.AuswahlSchliessen);
        // kurz gedrueckt bei offener Auswahl: schliesst sie, fuehrt nichts aus
        hud.Druecken(TimeSpan.FromSeconds(30));
        Assert.Equal(SpielHud.Schritt.AuswahlZu, hud.Loslassen());
        Assert.False(hud.AuswahlOffen);
        Assert.True(s.ImInnenraum);
        // eine Handlung der Auswahl ausfuehren schliesst sie und geht ueber den Kern
        Assert.True(hud.AuswahlZeigen(s));
        Assert.True(hud.Ausfuehren(s, StadtSpiel.HandlungZurStadt));
        Assert.False(hud.AuswahlOffen);
        Assert.False(s.ImInnenraum);
        // eine Handlung, die gerade nicht in der Liste steht, fuehrt der Kern nicht aus
        Assert.False(hud.Ausfuehren(s, StadtSpiel.HandlungZurStadt));
    }

    [Fact]
    public void Handlung_BeimEinrichten_KeineHandlungUndKeineAuswahl()
    {
        var s = AmAusgang();
        Assert.True(s.Handeln(StadtSpiel.HandlungEinrichten));
        var hud = Pc();
        Assert.Null(SpielHud.Haupt(s));
        Assert.Null(hud.FAnzeige(s));
        Assert.False(hud.AuswahlZeigen(s));
        Assert.False(hud.HaupthandlungAusfuehren(s));
    }

    [Fact]
    public void Handy_ZahlDesKerns_NichtJeBildNeuGerechnet_ReiterWieDieApp()
    {
        var s = AmAusgang();
        var hud = Handy();
        var zahl = hud.OffenZahl(s);
        Assert.Equal(Questlog.ZahlOffen(s), zahl);
        for (var i = 0; i < 50; i++)
        {
            Assert.Equal(zahl, hud.OffenZahl(s));
        }
        Assert.Equal(1, hud.OffenGerechnet);
        Assert.Equal(SpielHud.HandyZahlText(zahl), zahl > 0 ? zahl.ToString(CultureInfo.InvariantCulture) : "");
        Assert.Equal("", SpielHud.HandyZahlText(0));
        Assert.Equal("Handy, Aufträge, 3 offen", SpielHud.HandyName(3));
        var reiter = SpielHud.Reiterliste(s, uebersichtMoeglich: true);
        Assert.Equal(
            [
                (SpielHud.Reiter.Offen, string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Offen, Questlog.Offen(s).Count)),
                (SpielHud.Reiter.Erledigt, string.Format(CultureInfo.InvariantCulture, QuestlogTexte.Erledigt, Questlog.ZahlErledigte(s))),
                (SpielHud.Reiter.Karte, KarteTexte.Karte),
                (SpielHud.Reiter.Uebersicht, StadtTexte.Uebersicht),
            ], reiter);
        Assert.DoesNotContain(SpielHud.Reiterliste(s, uebersichtMoeglich: false), r => r.Reiter == SpielHud.Reiter.Uebersicht);
        Assert.Equal(SpielHud.Reiter.Offen, SpielHud.Start(SpielHud.Reiter.Uebersicht, false));
        Assert.Equal(SpielHud.Reiter.Uebersicht, SpielHud.Start(SpielHud.Reiter.Uebersicht, true));
        Assert.Equal("Handy", SpielHud.HandyTitel);
        Assert.Equal(StadtTexte.Verlassen, SpielHud.XName);
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(844, 390)]
    [InlineData(800, 1280)]
    [InlineData(1280, 800)]
    public void Lage_Handy_WieDieApp_NieAufDerKopfzeile(double breite, double hoehe)
    {
        const double oben = 60;
        var lage = Handy().Lage(breite, hoehe, oben, (110, 26));
        var bereich = new Sticks.Bereich(breite, hoehe, oben, 0);
        var standard = HandlungKnopf.Lage(bereich)!.Value;
        var (g, k) = HandlungKnopf.Groesse(breite, hoehe);
        Assert.Equal(new SpielHud.Rund(standard.Handlung.X, standard.Handlung.Y, g), lage.Handlung);
        Assert.Equal(new SpielHud.Rund(standard.Ich.X, standard.Ich.Y, k), lage.Ich);
        var t = HandlungKnopf.Telefon(bereich)!.Value;
        Assert.Equal(new SpielHud.Rund(t.X, t.Y, k), lage.Telefon);
        Assert.Equal(HandlungKnopf.Name(bereich, 110, 26)?.Ecke, lage.Name);
        foreach (var r in new[] { lage.Handlung!.Value, lage.Ich!.Value, lage.Telefon!.Value })
        {
            Assert.True(r.Y - (r.D / 2) >= oben, $"{r} ragt in die Kopfzeile");
            Assert.True(r.X - (r.D / 2) >= 0 && r.X + (r.D / 2) <= breite / 2, $"{r} nicht in der linken Haelfte");
        }
        // Auswahl links ueber den Knoepfen, ganz im Bild
        var (x, y) = Handy().AuswahlEcke(breite, hoehe, (200, 150), lage, 0);
        Assert.Equal(8, x);
        Assert.InRange(y, 8, hoehe - 150 - 8);
        // wie die App: die Unterkante liegt 8 ueber dem Hoechsten von Handlung, Ich-Sicht und Name (Name nie verdeckt)
        var kante = Math.Min(Math.Min(lage.Handlung.Value.Y - (lage.Handlung.Value.D / 2), lage.Ich.Value.Y - (lage.Ich.Value.D / 2)),
            lage.Name?.Y ?? double.MaxValue);
        if (kante - 8 - 150 >= 8)
        {
            Assert.Equal(kante - 8 - 150, y, 6);
        }
    }

    [Fact]
    public void Lage_Pc_IchUntenLinks_HandyDaneben_KeinHandlungsknopf()
    {
        var lage = Pc().Lage(1280, 720, 60, (110, 26));
        var (_, k) = HandlungKnopf.Groesse(1280, 720);
        Assert.Null(lage.Handlung);
        Assert.Null(lage.Name);
        Assert.Equal(new SpielHud.Rund(16 + (k / 2), 720 - 16 - (k / 2), k), lage.Ich);
        Assert.Equal(new SpielHud.Rund(16 + (k / 2) + k + 8, 720 - 16 - (k / 2), k), lage.Telefon);
        // Auswahl mittig ueber der Anzeige „F: …“
        var (x, y) = Pc().AuswahlEcke(1280, 720, (200, 150), lage, 650);
        Assert.Equal(540, x);
        Assert.Equal(650 - 8 - 150, y);
    }

    [Fact]
    public void X_SymbolfarbeWieDieApp()
    {
        Assert.Equal(Core.Design.Symbolfarbe.Auf("#22D3EE"), SpielHud.XSymbolFarbe("#22D3EE"));
        Assert.Equal(Core.Design.Symbolfarbe.Auf("#1E1B4B"), SpielHud.XSymbolFarbe("#1E1B4B"));
    }
}

/// <summary>P2-C2: die Symbole der runden Knoepfe sind dieselben Linien wie in der App (<c>DaumenKnopf.Zeichnen</c>).</summary>
public sealed class GodotP2HudSymboleTests
{
    [Theory]
    [InlineData("tuer")]
    [InlineData("bus")]
    [InlineData("hand")]
    [InlineData("telefon")]
    [InlineData("auge")]
    public void Symbol_GleicheLinienWieDieApp(string name)
    {
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "SpielSeite.Daumen.cs"));
        foreach (var (daten, dicke) in SpielHudSymbole.Roh(name))
        {
            if (daten.StartsWith('K'))
            {
                var w = daten[1..].Split(',');
                Assert.Contains($"Kopf({w[0]}, {w[1]}, {w[2]});", app, StringComparison.Ordinal);
                continue;
            }
            var erwartet = dicke == 2.4 ? $"Linie(\"{daten}\");" : $"Linie(\"{daten}\", {dicke.ToString(CultureInfo.InvariantCulture)});";
            Assert.Contains(erwartet, app, StringComparison.Ordinal);
        }
    }

    [Fact]
    public void Pfade_WerdenZuLinienzuegen()
    {
        foreach (var name in SpielHudSymbole.Namen)
        {
            var teile = SpielHudSymbole.Teile(name);
            Assert.NotEmpty(teile);
            Assert.All(teile, t => Assert.All(t.Punkte, p => Assert.InRange(p.X, 0, 24)));
            Assert.All(teile, t => Assert.All(t.Punkte, p => Assert.InRange(p.Y, 0, 24)));
        }
        // geschlossener Pfad endet am Anfang, Q wird in 8 Stuecke geteilt
        var auge = SpielHudSymbole.Zerlegen("M2,12 Q12,3 22,12 Q12,21 2,12 Z", 2.2);
        Assert.Single(auge);
        Assert.Equal(auge[0].Punkte[0], auge[0].Punkte[^1]);
        Assert.Equal(1 + 8 + 8 + 1, auge[0].Punkte.Count);
        Assert.Throws<FormatException>(() => SpielHudSymbole.Zerlegen("M0,0 C1,1 2,2 3,3", 1));
    }
}

/// <summary>
/// P2-C2 Weisung GP-64 Wunsch 1: Haltungs-Knoepfe und Sticks des Godot-Spiels wie im alten Spiel. Abnahmesaetze:
/// (1) die Knoepfe liegen wie <see cref="HaltungKnopf"/> der App (Handy gross ueber dem rechten Daumen, PC klein unten rechts mit
///     der Taste darunter: Springen Leertaste, Hinknien C, Hinlegen X nach Tastenbelegung);
/// (2) das Symbol zeigt die naechste Haltung, die aktuelle Haltung leuchtet; ausgefuehrt wird nur ueber den Kern;
/// (3) am Handy stehen beide Sticks fest sichtbar an ihrem Platz (<see cref="KnopfAnordnung.Standard"/>) und halten die Knoepfe frei;
///     am PC gibt es keine festen Sticks (wie die alte App);
/// (4) die Figuren sind dieselben Linien wie <c>DaumenKnopf.Figuren</c> der App.
/// </summary>
public sealed class GodotP2HudHaltungTests
{
    private static StadtSpiel Frei() =>
        SpielHaltungGehenTests.FreieStelle(SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel()));

    private static SpielHud Pc(string? json = null) =>
        new(SpielHud.Optionen.Lesen(JsonNode.Parse(json ?? "{}")!.AsObject()), daumen: false);

    private static SpielHud Handy() => new(SpielHud.Optionen.Vorgabe, daumen: true);

    [Theory]
    [InlineData(390, 844)]
    [InlineData(844, 390)]
    [InlineData(1280, 800)]
    public void Handy_LageUndGroesseWieHaltungKnopf(double breite, double hoehe)
    {
        var s = Frei();
        var b = new Sticks.Bereich(breite, hoehe, 60, 0);
        var l = HaltungKnopf.Lage(b)!.Value;
        var (g, k) = HaltungKnopf.Groessen(breite, hoehe);
        var knoepfe = Handy().Haltungen(s, breite, hoehe, 60);
        Assert.Equal(new SpielHud.Rund(l.Springen.X, l.Springen.Y, g), knoepfe.Single(h => h.Art == HaltungKnopf.Knopf.Springen).Kreis);
        Assert.Equal(new SpielHud.Rund(l.Knien.X, l.Knien.Y, k), knoepfe.Single(h => h.Art == HaltungKnopf.Knopf.Knien).Kreis);
        Assert.Equal(l.Liegen is null ? 2 : 3, knoepfe.Count);
        Assert.All(knoepfe, h => Assert.Null(h.Taste));
    }

    [Fact]
    public void Pc_KleinUntenRechts_TasteDarunter_NachTastenbelegung()
    {
        var s = Frei();
        var b = new Sticks.Bereich(1280, 720, 60, 0);
        var l = HaltungKnopf.LageTasten(b)!.Value;
        var (g, k) = HaltungKnopf.GroessenTasten;
        var knoepfe = Pc().Haltungen(s, 1280, 720, 60);
        Assert.Equal(3, knoepfe.Count);
        Assert.Equal(new SpielHud.Rund(l.Springen.X, l.Springen.Y, g), knoepfe[0].Kreis);
        Assert.Equal(new SpielHud.Rund(l.Knien.X, l.Knien.Y, k), knoepfe[1].Kreis);
        Assert.Equal(new SpielHud.Rund(l.Liegen!.Value.X, l.Liegen.Value.Y, k), knoepfe[2].Kreis);
        Assert.Equal([Tastenbelegung.Anzeige("Space"), "C", "X"], knoepfe.Select(h => h.Taste));
        Assert.Equal([SpielProbeTexte.KnopfSpringen, SpielProbeTexte.KnopfHinknien, SpielProbeTexte.KnopfHinlegen], knoepfe.Select(h => h.Name));
        // eigene Belegung wird angezeigt
        var eigen = Pc("{\"tasten\":{\"ducken\":\"K\"}}").Haltungen(s, 1280, 720, 60);
        Assert.Equal("K", eigen[1].Taste);
        Assert.Equal(Tastenbelegung.Ducken, Pc().HaltungTaste("C"));
        Assert.Equal(Tastenbelegung.Kriechen, Pc().HaltungTaste("X"));
        Assert.Equal(Tastenbelegung.Springen, Pc().HaltungTaste("Space"));
        Assert.Null(Pc().HaltungTaste("F"));
        Assert.Null(Pc().HaltungTaste(null));
    }

    [Fact]
    public void Symbol_NaechsteHaltung_AktuelleLeuchtet_NurUeberDenKern()
    {
        var s = Frei();
        var hud = Pc();
        Assert.Equal(["springen", "knien", "liegen"], hud.Haltungen(s, 1280, 720, 60).Select(h => h.Symbol));
        Assert.All(hud.Haltungen(s, 1280, 720, 60), h => Assert.False(h.Leuchtet));
        // kurz auf Knien = hinknien (Kern), Knopf zeigt Aufstehen und leuchtet
        var a = SpielHud.HaltungAufgabe(HaltungKnopf.Knopf.Knien, s.Koerper, lang: false)!;
        SpielHud.HaltungAusfuehren(s, a);
        Assert.Equal(Koerperhaltung.Ducken, s.Koerper);
        var knien = hud.Haltungen(s, 1280, 720, 60)[1];
        Assert.Equal(("aufstehen", true, SpielProbeTexte.KnopfAufstehen), (knien.Symbol, knien.Leuchtet, knien.Name));
        // lang = hinlegen
        SpielHud.HaltungAusfuehren(s, SpielHud.HaltungAufgabe(HaltungKnopf.Knopf.Knien, s.Koerper, lang: true)!);
        Assert.Equal(Koerperhaltung.Kriechen, s.Koerper);
        var liegen = hud.Haltungen(s, 1280, 720, 60)[2];
        Assert.Equal(("aufstehen", true), (liegen.Symbol, liegen.Leuchtet));
        // Liegen-Knopf noch einmal = aufstehen
        SpielHud.HaltungAusfuehren(s, SpielHud.HaltungAufgabe(HaltungKnopf.Knopf.Liegen, s.Koerper, lang: false)!);
        Assert.Equal(Koerperhaltung.Stehen, s.Koerper);
        Assert.Throws<ArgumentException>(() => SpielHud.HaltungAusfuehren(s, Tastenbelegung.Handeln));
    }

    [Fact]
    public void Zustandswahl_WieHandlungModusDerApp_VolleTafelNurBeimEinrichten()
    {
        // Weisung GP-70 Fund C12: die App zeigt mit 3D die Handlung (Auge, „F: …“, Hinweis oben) ausser beim Einrichten
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "SpielSeite.Handlung.cs"));
        Assert.Contains("public bool HandlungModus => !MenueAltFuerTests && Flaeche.GlBereit && !_ersatz.IsVisible && Spiel is { Einrichten: false };",
            app, StringComparison.Ordinal);
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        Assert.True(SpielHud.HandlungModus(s));
        Assert.NotNull(SpielHud.Haupt(s));
        Assert.True(s.Handeln(StadtSpiel.HandlungEinrichten));
        Assert.False(SpielHud.HandlungModus(s));
        Assert.Null(SpielHud.Haupt(s));
        s.EinrichtenUmschalten();
        Assert.True(SpielHud.HandlungModus(s));
        // in der Handlung ist die Ich-Sicht auf jedem Geraet das runde Auge im Feld Ich (PC unten links, Handy neben der Handlung)
        foreach (var (hud, b, h) in new[] { (Pc(), 1280.0, 720.0), (Handy(), 844.0, 390.0), (Handy(), 390.0, 844.0) })
        {
            Assert.NotNull(hud.Lage(b, h, 60, (110, 26)).Ich);
        }
    }

    [Fact]
    public void Haltungen_Leer_WennDerKoerperNichtKann()
    {
        var s = SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel());
        Assert.True(s.Handeln(StadtSpiel.HandlungEinrichten));
        Assert.False(s.KoerperMoeglich);
        Assert.Empty(Pc().Haltungen(s, 1280, 720, 60));
        Assert.Empty(Handy().Haltungen(s, 390, 844, 60));
    }

    [Theory]
    [InlineData(390, 844)]
    [InlineData(844, 390)]
    public void Sticks_Handy_FestAmPlatzDerApp_KnoepfeFrei(double breite, double hoehe)
    {
        var grund = new Sticks.Bereich(breite, hoehe, 60, 0);
        var b = Handy().StickBereich(grund, haltungSichtbar: true, linksSichtbar: true, telefonSichtbar: true);
        var lagen = KnopfAnordnung.Standard(grund);
        foreach (var (k, fest) in new[] { (KnopfAnordnung.Knopf.StickLinks, b.FestLinks), (KnopfAnordnung.Knopf.StickRechts, b.FestRechts) })
        {
            var p = lagen[k];
            Assert.Equal((p.X, p.Y, KnopfAnordnung.Durchmesser(k, grund, p.Prozent) / 2), fest);
        }
        Assert.Equal(HaltungKnopf.Sperre(grund), b.Sperre);
        Assert.Equal(HandlungKnopf.Sperre(grund), b.SperreLinks);
        Assert.Equal(HandlungKnopf.TelefonSperre(grund), b.SperreTelefon);
        // ohne Knoepfe keine Sperre
        var ohne = Handy().StickBereich(grund, false, false, false);
        Assert.Equal(default, ohne.Sperre);
        Assert.NotNull(ohne.FestLinks);
        // PC wie die alte App: keine festen Sticks
        var pc = Pc().StickBereich(grund, true, true, true);
        Assert.Equal(grund, pc);
        Assert.Null(pc.FestLinks);
    }

    [Fact]
    public void Stick_LaufendUnterDemDaumen_SonstFestInRuhe()
    {
        Assert.Null(SpielHud.Stick(null, null));
        var fest = SpielHud.Stick(null, (100, 200, 60))!.Value;
        Assert.Equal(new SpielHud.StickBild(100, 200, 60, 100, 200), fest);
        Assert.Equal(27, fest.KnopfR, 9);
    }

    [Theory]
    [InlineData("aufstehen", "Aufstehen")]
    [InlineData("springen", "Springen")]
    [InlineData("knien", "Knien")]
    [InlineData("liegen", "Liegen")]
    public void Figur_GleicheWerteWieDieApp(string name, string symbol)
    {
        var app = File.ReadAllText(Path.Combine(Pfade.Wurzel, "src", "Lernplattform.App", "Spiel", "SpielSeite.Daumen.cs"));
        var teile = string.Join(", ", SpielHudSymbole.Figuren[name].Select(t =>
            $"('{t.Art}', [{string.Join(", ", t.Werte.Select(w => w.ToString(CultureInfo.InvariantCulture)))}])"));
        static string Ohne(string t) => string.Concat(t.Where(c => !char.IsWhiteSpace(c)));
        Assert.Contains(Ohne($"[DaumenSymbol.{symbol}] = [{teile}]"), Ohne(app), StringComparison.Ordinal);
        Assert.NotEmpty(SpielHudSymbole.Teile(name));
    }
}
