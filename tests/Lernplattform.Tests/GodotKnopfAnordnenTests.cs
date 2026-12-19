using System.Text.Json.Nodes;
using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.Core.Texte;
using Lernplattform.GodotTeil;
using K = Lernplattform.Core.Spiel.KnopfAnordnung.Knopf;

namespace Lernplattform.Tests;

/// <summary>
/// Luecke L4 Teil 2 (Umstieg Godot, Weisungen GU-01/GU-02): „Knöpfe anordnen“ im Godot-Spiel wie der Bearbeiten-Modus der alten
/// Spielseite. Abnahmesaetze (Nicos Ziel „dieselbe Bedienung wie im alten Spiel“):
/// (1) Knopf ziehen: er folgt und rastet ein, an ungueltiger Stelle ist er rot und springt beim Loslassen zurueck; die
///     Trefferflaeche ist mindestens 40 Punkte, auch fuer einen kleinen Knopf;
/// (2) Groesse 50 bis 150 %, Pfeile, Raster, Aus-/Einblenden, „Standard“ (holt auch alle ausgeblendeten zurueck); hoch und quer
///     je eigene Anordnung;
/// (3) „Fertig“ speichert genau das Gezeigte (die App setzt es und das Spiel zeigt es danach), „Abbrechen“ nichts ausser dem Raster;
///     ungueltige Rueckgaben werden nie still gespeichert;
/// (4) die untere Tafel beim Einrichten wird ausgespart: eine Anordnung, die dort laege, gilt dann nicht (Standard, Hinweis).
/// </summary>
public sealed class GodotKnopfAnordnenTests
{
    private static readonly Sticks.Bereich Hoch = new(390, 844, 60, 0);
    private static readonly Sticks.Bereich Quer = new(844, 390, 60, 0);

    private static AnordnenSitzung Neu(Sticks.Bereich b, bool raster = true)
    {
        var s = new AnordnenSitzung(new Dictionary<string, Dictionary<K, KnopfAnordnung.Gemerkt>>(), new HashSet<K>(), raster);
        Assert.True(s.Legen(b, default));
        return s;
    }

    /// <summary>Eine erlaubte Stelle auf dem 8er-Raster, mindestens 60 Punkte weg von der jetzigen (oben links zuerst).</summary>
    private static (double X, double Y) GuteStelle(AnordnenSitzung s, K k)
    {
        var p = s.Lagen[k];
        for (var y = 80.0; y < s.Bereich.Hoehe; y += 8)
        {
            for (var x = 8.0; x < s.Bereich.Breite; x += 8)
            {
                var q = p with { X = x, Y = y };
                if (Math.Abs(x - p.X) + Math.Abs(y - p.Y) >= 60
                    && KnopfAnordnung.PruefenEiner(s.Lagen, k, q, s.Bereich, s.Sicher, aus: new HashSet<K>()) == KnopfAnordnung.Fehler.Keiner)
                {
                    return (x, y);
                }
            }
        }
        throw new InvalidOperationException("keine freie Stelle");
    }

    /// <summary>Knopf an eine gute Stelle ziehen (Griff 3 Punkte neben der Mitte, Ziel 3 Punkte neben dem Raster).</summary>
    private static void Verschieben(AnordnenSitzung s, K k)
    {
        var p = s.Lagen[k];
        var (x, y) = GuteStelle(s, k);
        Assert.True(s.Druecken(p.X + 3, p.Y + 3));
        s.Ziehen(x + 3 + 2, y + 3 + 2);
        Assert.Equal(KnopfAnordnung.Fehler.Keiner, s.Fehler);
        s.Loslassen();
        Assert.Equal((x, y), (s.Lagen[k].X, s.Lagen[k].Y));
    }

    [Fact]
    public void Ziehen_FolgtRastetEin_UngueltigRotUndZurueck()
    {
        var s = Neu(Hoch);
        // folgt dem Finger und rastet auf 8 Punkte ein (Ziel 2 Punkte neben dem Raster)
        Verschieben(s, K.Springen);
        var neu = s.Lagen[K.Springen];
        Assert.Equal(K.Springen, s.Gewaehlt);
        Assert.Contains("hoch", s.Geaendert);
        // auf einen anderen Knopf: rot, Hinweis nennt den Grund, beim Loslassen zurueck an die letzte gute Stelle
        var ziel = s.Lagen[K.Handlung];
        Assert.True(s.Druecken(neu.X, neu.Y));
        s.Ziehen(ziel.X, ziel.Y);
        Assert.Equal(K.Springen, s.Rot);
        Assert.NotEqual(KnopfAnordnung.Fehler.Keiner, s.Fehler);
        Assert.StartsWith(AnordnenSitzung.FehlerText(s.Fehler), s.Hinweis);
        Assert.EndsWith(SpielProbeTexte.AnordnenZurueck, s.Hinweis);
        s.Loslassen();
        Assert.Equal(neu, s.Lagen[K.Springen]);
        Assert.Null(s.Rot);
        // Raster aus: kein Einrasten (Gegenprobe)
        var ohne = Neu(Hoch, raster: false);
        var p = ohne.Lagen[K.Springen];
        var (gx, gy) = GuteStelle(ohne, K.Springen);
        Assert.True(ohne.Druecken(p.X, p.Y));
        ohne.Ziehen(gx + 1.3, gy + 1.3);
        Assert.Equal(gx + 1.3, ohne.Lagen[K.Springen].X, 6);
    }

    [Fact]
    public void Trefferflaeche_MindestensVierzig()
    {
        var s = Neu(Hoch);
        Assert.True(s.Druecken(s.Lagen[K.Ich].X, s.Lagen[K.Ich].Y));
        Assert.True(s.Groesse(KnopfAnordnung.GroesseMin));
        s.Loslassen();
        var p = s.Lagen[K.Ich];
        var d = KnopfAnordnung.Durchmesser(K.Ich, Hoch, p.Prozent);
        Assert.True(d < KnopfAnordnung.TrefferMin, $"Ich-Sicht bei 50 % = {d} Punkte");
        // knapp neben dem Knopf, aber in der 40-Punkte-Flaeche: getroffen
        var abstand = (KnopfAnordnung.TrefferMin / 2) - 1;
        Assert.True(abstand > d / 2);
        s.Waehlen(null);
        Assert.True(s.Druecken(p.X + abstand, p.Y));
        Assert.Equal(K.Ich, s.Gewaehlt);
        s.Loslassen();
        // Gegenprobe: ausserhalb der 40 Punkte nicht
        Assert.False(s.Druecken(p.X + (KnopfAnordnung.TrefferMin / 2) + 1, p.Y));
        Assert.Null(s.Gewaehlt);
    }

    [Fact]
    public void Groesse_Pfeile_Ausblenden_Standard()
    {
        var s = Neu(Hoch);
        s.Waehlen(K.Telefon);
        Assert.True(s.Groesse(120));
        Assert.Equal(120, s.Lagen[K.Telefon].Prozent);
        // zu gross fuer die Stelle: rot, bleibt bei der letzten passenden Groesse
        s.Waehlen(K.Handlung);
        var vorher = s.Lagen[K.Handlung];
        if (!s.Groesse(KnopfAnordnung.GroesseMax))
        {
            Assert.Equal(K.Handlung, s.Rot);
            Assert.Equal(vorher, s.Lagen[K.Handlung]);
        }
        s.Waehlen(K.Springen);
        var vor = s.Lagen[K.Springen];
        Assert.True(s.Schritt(-1, 0));
        Assert.Equal(KnopfAnordnung.Einrasten(vor with { X = vor.X - KnopfAnordnung.Raster }).X, s.Lagen[K.Springen].X, 6);
        Assert.True(s.Lagen[K.Springen].X < vor.X);
        // ausblenden: Hinweis nennt die Folge, „Alle einblenden“ holt ihn zurueck
        Assert.True(s.AusblendenUmschalten());
        Assert.Contains(K.Springen, s.Aus);
        Assert.Equal(string.Format(System.Globalization.CultureInfo.InvariantCulture, SpielProbeTexte.AusgeblendetHinweis,
            SpielProbeTexte.KnopfSpringen, SpielProbeTexte.AusFolgeSpringen), s.Hinweis);
        Assert.True(s.AlleEinblenden());
        Assert.Empty(s.Aus);
        // Stick ausblenden: „Platz fuer den Stick“ nur, wenn er keine eigene Lage hat (feste Sticks haben eine)
        s.Waehlen(K.StickLinks);
        Assert.True(s.AusblendenUmschalten());
        Assert.Contains(K.StickLinks, s.Aus);
        // Standard holt alles zurueck (Nico 5a)
        s.StandardSetzen();
        Assert.Empty(s.Aus);
        Assert.True(KnopfAnordnung.IstStandard(s.Lagen, Hoch));
        Assert.Null(s.Ergebnis(true)![AnordnenSitzung.SchluesselAnordnung]!["hoch"]);
        Assert.Contains("Hochformat", s.StandardFrage);
    }

    [Fact]
    public void HochUndQuer_JeEigeneAnordnung()
    {
        var s = Neu(Hoch);
        Verschieben(s, K.Springen);
        var hochLage = s.Lagen[K.Springen];
        // gedreht: quer zeigt den Standard, zurueck gedreht wieder die eigene Lage
        Assert.True(s.Legen(Quer, default));
        Assert.Equal("quer", s.Ausrichtung);
        Assert.True(KnopfAnordnung.IstStandard(s.Lagen, Quer));
        Assert.True(s.Legen(Hoch, default));
        Assert.Equal(hochLage, s.Lagen[K.Springen]);
        Assert.False(s.Legen(Hoch, default));
        var e = s.Ergebnis(true)!;
        Assert.NotNull(e[AnordnenSitzung.SchluesselAnordnung]!["hoch"]);
        Assert.False(((JsonObject)e[AnordnenSitzung.SchluesselAnordnung]!).ContainsKey("quer") && e[AnordnenSitzung.SchluesselAnordnung]!["quer"] is not null);
    }

    [Fact]
    public void Fertig_AppSpeichertGenauDasGezeigte_AbbrechenNurRaster()
    {
        var s = Neu(Hoch);
        Verschieben(s, K.Springen);
        s.Waehlen(K.Liegen);
        Assert.True(s.AusblendenUmschalten());
        s.RasterSetzen(false);
        var gezeigt = s.Lagen.ToDictionary(e => e.Key, e => e.Value);
        // Weg ueber die Rueckgabe-Datei (wie im Spiel)
        var rueck = Rueckgabe.Lesen(new Rueckgabe("gl", 0, 0, 0, 0, "anordnen_fertig") { Knoepfe = s.Ergebnis(true) }.Json())!;
        var werte = new JsonObject { ["anderes"] = 1 };
        Assert.True(AnordnenSitzung.Anwenden(werte, rueck.Knoepfe!));
        Assert.Equal(1, (int)werte["anderes"]!);
        Assert.False(KnopfAnordnung.RasterLesen(werte));
        Assert.Equal(new HashSet<K> { K.Liegen }, KnopfAnordnung.AusLesen(werte));
        var gemerkt = KnopfAnordnung.Lesen(werte);
        using (KnopfAnordnung.FuerTests(gemerkt, false, KnopfAnordnung.AusLesen(werte)))
        {
            // das Spiel zeigt danach genau diese Lagen (SpielHud.Eigene wie die App)
            var eigene = new SpielHud(SpielHud.Optionen.Vorgabe, daumen: true).Eigene(Hoch);
            Assert.NotNull(eigene);
            foreach (var k in KnopfAnordnung.Alle)
            {
                Assert.Equal(gezeigt[k].X, eigene![k].X, 1);
                Assert.Equal(gezeigt[k].Y, eigene[k].Y, 1);
                Assert.Equal(gezeigt[k].Prozent, eigene[k].Prozent);
            }
            // eine neue Sitzung beginnt mit dem Gespeicherten
            var weiter = AnordnenSitzung.AusGespeichertem();
            Assert.True(weiter.Legen(Hoch, default));
            Assert.Equal(eigene![K.Springen].X, weiter.Lagen[K.Springen].X, 1);
            Assert.Contains(K.Liegen, weiter.Aus);
            Assert.False(weiter.Raster);
        }
        // Abbrechen: nur der Raster-Schalter
        var ab = s.Ergebnis(false)!;
        Assert.Equal([AnordnenSitzung.SchluesselRaster], ab.Select(e => e.Key));
        // nichts geaendert: kein Ergebnis
        Assert.Null(Neu(Hoch).Ergebnis(false));
    }

    [Fact]
    public void Anwenden_Ungueltig_NieStill()
    {
        var werte = new JsonObject();
        var kaputt = new JsonObject
        {
            [AnordnenSitzung.SchluesselAnordnung] = new JsonObject { ["hoch"] = new JsonObject { ["springen"] = new JsonObject { ["ecke"] = "xx" } }, ["schief"] = null },
            [AnordnenSitzung.SchluesselAus] = new JsonArray("springen", "gibtsnicht"),
            [AnordnenSitzung.SchluesselRaster] = "ja",
        };
        Assert.False(AnordnenSitzung.Anwenden(werte, kaputt));
        Assert.Empty(KnopfAnordnung.Lesen(werte));
        Assert.True(KnopfAnordnung.RasterLesen(werte));
        Assert.Equal(new HashSet<K> { K.Springen }, KnopfAnordnung.AusLesen(werte));
        // Gegenprobe: null = Standard (Eintrag weg) ist gueltig
        var mit = new JsonObject();
        KnopfAnordnung.Wert(mit, "hoch", KnopfAnordnung.Standard(Hoch).ToDictionary(e => e.Key, e => KnopfAnordnung.Merken(e.Value, Hoch)));
        Assert.True(AnordnenSitzung.Anwenden(mit, new JsonObject { [AnordnenSitzung.SchluesselAnordnung] = new JsonObject { ["hoch"] = null } }));
        Assert.Null(mit[KnopfAnordnung.Schluessel]);
    }

    [Fact]
    public void Uebergabe_Anordnen_HinUndZurueck()
    {
        var u = new Uebergabe("mittel", "2026-12-18", "Handy", "1.66.0") { Anordnen = true };
        Assert.True(Uebergabe.Lesen(u.Json())!.Anordnen);
        Assert.False(Uebergabe.Lesen(new Uebergabe("mittel", "2026-12-18", "Handy", "1.66.0").Json())!.Anordnen);
        Assert.DoesNotContain("anordnen", new Uebergabe("mittel", "2026-12-18", "Handy", "1.66.0").Json());
        Assert.Null(Rueckgabe.Lesen(new Rueckgabe("gl", 0, 0, 0, 0, "zurueck").Json())!.Knoepfe);
    }

    [Fact]
    public void EinrichtenLeiste_Ausgespart()
    {
        // eigene Anordnung: Handlung unten mittig (wo beim Einrichten die untere Tafel liegt)
        var a = KnopfAnordnung.Standard(Quer);
        var rest = a.Where(e => e.Key != K.Handlung).ToDictionary(e => e.Key, e => e.Value);
        var p = KnopfAnordnung.NaechsteErlaubte(rest, K.Handlung, a[K.Handlung] with { X = 422, Y = 340 }, Quer, ohneStick: false);
        Assert.NotNull(p);
        a[K.Handlung] = p.Value;
        Assert.True(p.Value.Y > 300, $"Handlung bei {p.Value}");
        var gemerkt = new Dictionary<string, Dictionary<K, KnopfAnordnung.Gemerkt>> { ["quer"] = a.ToDictionary(e => e.Key, e => KnopfAnordnung.Merken(e.Value, Quer)) };
        using (KnopfAnordnung.FuerTests(gemerkt))
        {
            // ohne untere Tafel: gilt (Gegenprobe)
            var hud = new SpielHud(SpielHud.Optionen.Vorgabe, daumen: true);
            Assert.NotNull(hud.Eigene(Quer));
            Assert.False(hud.PasstNicht);
            // mit unterer Tafel (Einrichten, mittig 720 breit wie Haupt.SpielHudEinrichten): wie die App (GrundBereich) liegt dann
            // kein Knopf auf der Tafel (eingepasst oder Standard mit Hinweis)
            var einrichten = Quer with { Unten = 120, LeisteVon = 62, LeisteBis = 782 };
            var hud2 = new SpielHud(SpielHud.Optionen.Vorgabe, daumen: true);
            var mit = hud2.Eigene(einrichten);
            var app = KnopfAnordnung.Wirksam(einrichten, default, out var appPasstNicht);
            Assert.Equal(app is null, mit is null);
            Assert.Equal(appPasstNicht, hud2.PasstNicht);
            Assert.Equal(KnopfAnordnung.Fehler.Keiner, KnopfAnordnung.Pruefen(mit ?? KnopfAnordnung.Standard(einrichten), einrichten).Fehler);
            // Gegenprobe: ohne Aussparung (bis L4 Teil 1) laege die Handlung auf der Tafel
            Assert.NotEqual(KnopfAnordnung.Fehler.Keiner, KnopfAnordnung.Pruefen(hud.Eigene(Quer)!, einrichten).Fehler);
        }
    }
}
