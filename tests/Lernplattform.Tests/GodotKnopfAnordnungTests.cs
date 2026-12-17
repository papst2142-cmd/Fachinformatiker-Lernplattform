using Lernplattform.Core.Spiel;
using Lernplattform.Core.Spiel.Probe;
using Lernplattform.GodotTeil;

namespace Lernplattform.Tests;

/// <summary>
/// Luecke L4 Teil 1 (Umstieg Godot, Weisungen GU-01/GU-02): die in den Optionen „Knöpfe anordnen“ gespeicherte Anordnung gilt auch
/// im Godot-Spiel wie in der alten Spielseite. Abnahmesaetze (Nicos Ziel „dieselbe Bedienung wie im alten Spiel“):
/// (1) Handy und Tablet: jeder Knopf (Handlung, Ich-Sicht, Handy, Springen, Hinknien, Hinlegen) steht an seiner gemerkten Stelle
///     in seiner gemerkten Groesse; die Sticks stehen an ihrer gemerkten Stelle und jeder sichtbare Knopf haelt seine Flaeche frei;
/// (2) ausgeblendete Knoepfe fehlen, ein ausgeblendeter Stick erscheint erst unter dem Daumen;
/// (3) ohne gespeicherte Anordnung bleibt alles wie bisher (Standard), am PC gilt nie eine Anordnung;
/// (4) passt die gemerkte Anordnung nicht auf den Bildschirm, gilt der Standard (wie die App).
/// </summary>
public sealed class GodotKnopfAnordnungTests
{
    private static SpielHud Handy() => new(SpielHud.Optionen.Vorgabe, daumen: true);

    private static SpielHud Pc() => new(SpielHud.Optionen.Vorgabe, daumen: false);

    private static StadtSpiel Frei() =>
        SpielHaltungGehenTests.FreieStelle(SpielHaltungBedienungTests.ZuHause(SpielHaltungBedienungTests.NeuesSpiel()));

    /// <summary>Eine eigene, gueltige Anordnung: Springen verschoben, Ich-Sicht 80 %, Handy 120 % (je naechste erlaubte Stelle).</summary>
    private static Dictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Platz> Eigene(Sticks.Bereich b)
    {
        var a = KnopfAnordnung.Standard(b);
        foreach (var (k, dx, dy, prozent) in new[]
        {
            (KnopfAnordnung.Knopf.Springen, -30.0, -90.0, 100), (KnopfAnordnung.Knopf.Ich, 0.0, 0.0, 80), (KnopfAnordnung.Knopf.Telefon, 10.0, -20.0, 120),
        })
        {
            var rest = a.Where(e => e.Key != k).ToDictionary(e => e.Key, e => e.Value);
            var p = KnopfAnordnung.NaechsteErlaubte(rest, k, a[k] with { X = a[k].X + dx, Y = a[k].Y + dy, Prozent = prozent }, b, ohneStick: false);
            Assert.NotNull(p);
            a[k] = p.Value;
        }
        Assert.Equal(KnopfAnordnung.Fehler.Keiner, KnopfAnordnung.Pruefen(a, b).Fehler);
        Assert.False(KnopfAnordnung.IstStandard(a, b));
        return a;
    }

    private static Dictionary<string, Dictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Gemerkt>> Gemerkt(Sticks.Bereich b,
        Dictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Platz> a) =>
        new() { [KnopfAnordnung.Ausrichtung(b)] = a.ToDictionary(e => e.Key, e => KnopfAnordnung.Merken(e.Value, b)) };

    [Theory]
    [InlineData(390, 844)]
    [InlineData(844, 390)]
    public void EigeneAnordnung_JederKnopfAnSeinerStelleUndGroesse(double breite, double hoehe)
    {
        var b = new Sticks.Bereich(breite, hoehe, 60, 0);
        var soll = Eigene(b);
        using (KnopfAnordnung.FuerTests(Gemerkt(b, soll)))
        {
            var hud = Handy();
            var eigene = hud.Eigene(b);
            Assert.NotNull(eigene);
            Assert.False(hud.PasstNicht);
            // wie die App: dieselbe Anordnung wie KnopfAnordnung.Wirksam
            var app = KnopfAnordnung.Wirksam(b, default, out _)!;
            Assert.Equal(app.OrderBy(e => e.Key).ToList(), eigene!.OrderBy(e => e.Key).ToList());
            SpielHud.Rund R(KnopfAnordnung.Knopf k) => new(eigene[k].X, eigene[k].Y, KnopfAnordnung.Durchmesser(k, b, eigene[k].Prozent));
            var lage = hud.Lage(breite, hoehe, 60, (80, 24), eigene);
            Assert.Equal(R(KnopfAnordnung.Knopf.Handlung), lage.Handlung);
            Assert.Equal(R(KnopfAnordnung.Knopf.Ich), lage.Ich);
            Assert.Equal(R(KnopfAnordnung.Knopf.Telefon), lage.Telefon);
            // Gegenprobe: die Ich-Sicht ist wirklich kleiner als im Standard, das Handy groesser
            var standard = hud.Lage(breite, hoehe, 60, (80, 24));
            Assert.True(lage.Ich!.Value.D < standard.Ich!.Value.D);
            Assert.True(lage.Telefon!.Value.D > standard.Telefon!.Value.D);
            var knoepfe = hud.Haltungen(Frei(), breite, hoehe, 60, eigene);
            Assert.Equal(R(KnopfAnordnung.Knopf.Springen), knoepfe.Single(h => h.Art == HaltungKnopf.Knopf.Springen).Kreis);
            Assert.Equal(R(KnopfAnordnung.Knopf.Knien), knoepfe.Single(h => h.Art == HaltungKnopf.Knopf.Knien).Kreis);
            Assert.NotEqual(hud.Haltungen(Frei(), breite, hoehe, 60).Single(h => h.Art == HaltungKnopf.Knopf.Springen).Kreis,
                knoepfe.Single(h => h.Art == HaltungKnopf.Knopf.Springen).Kreis);
            // Sticks an ihrer Stelle, je Knopf eine Flaeche frei (keine festen Sperren mehr)
            var sb = hud.StickBereich(b, true, true, true, eigene);
            var links = eigene[KnopfAnordnung.Knopf.StickLinks];
            Assert.Equal((links.X, links.Y, KnopfAnordnung.Durchmesser(KnopfAnordnung.Knopf.StickLinks, b, links.Prozent) / 2), sb.FestLinks);
            Assert.Equal(KnopfAnordnung.Sperren(KnopfAnordnung.Sichtbare(eigene), b), sb.Flaechen);
            Assert.Equal(default, sb.Sperre);
            Assert.True(sb.Gesperrt(eigene[KnopfAnordnung.Knopf.Springen].X, eigene[KnopfAnordnung.Knopf.Springen].Y));
        }
    }

    [Fact]
    public void Ausgeblendet_KnopfFehlt_StickErstUnterDemDaumen()
    {
        var b = new Sticks.Bereich(390, 844, 60, 0);
        var aus = new HashSet<KnopfAnordnung.Knopf> { KnopfAnordnung.Knopf.Ich, KnopfAnordnung.Knopf.Liegen, KnopfAnordnung.Knopf.StickLinks };
        using (KnopfAnordnung.FuerTests(null, aus: aus))
        {
            var hud = Handy();
            Assert.Null(hud.Eigene(b));
            var lage = hud.Lage(390, 844, 60, (80, 24));
            Assert.Null(lage.Ich);
            Assert.NotNull(lage.Handlung);
            Assert.NotNull(lage.Telefon);
            var knoepfe = hud.Haltungen(Frei(), 390, 844, 60);
            Assert.DoesNotContain(knoepfe, h => h.Art == HaltungKnopf.Knopf.Liegen);
            Assert.Contains(knoepfe, h => h.Art == HaltungKnopf.Knopf.Springen);
            var sb = hud.StickBereich(b, true, true, true);
            Assert.Null(sb.FestLinks);
            Assert.NotNull(sb.FestRechts);
            // wie die App: ist ein Knopf aus, gelten die Flaechen der sichtbaren Knoepfe (Standard-Lagen)
            Assert.Equal(KnopfAnordnung.Sperren(KnopfAnordnung.Sichtbare(KnopfAnordnung.Standard(b)), b), sb.Flaechen);
            // Gegenprobe PC: nichts ausgeblendet
            Assert.NotNull(Pc().Lage(1280, 720, 60, (80, 24)).Ich);
        }
    }

    [Fact]
    public void OhneAnordnung_Standard_PcNie()
    {
        var b = new Sticks.Bereich(390, 844, 60, 0);
        using (KnopfAnordnung.FuerTests([]))
        {
            Assert.Null(Handy().Eigene(b));
            var sb = Handy().StickBereich(b, true, true, true);
            Assert.Equal(HaltungKnopf.Sperre(b), sb.Sperre);
        }
        using (KnopfAnordnung.FuerTests(Gemerkt(b, Eigene(b))))
        {
            Assert.Null(Pc().Eigene(b));
            Assert.NotNull(Handy().Eigene(b));
            // andere Ausrichtung ohne eigene Anordnung: Standard
            Assert.Null(Handy().Eigene(new Sticks.Bereich(844, 390, 60, 0)));
        }
    }

    [Fact]
    public void PasstNicht_StandardWieDieApp()
    {
        var gross = new Sticks.Bereich(1280, 1600, 60, 0);
        var a = KnopfAnordnung.Standard(gross);
        // Handlung weit oben links: auf einem kleinen Bild hoch liegt die Stelle nicht mehr frei bzw. ausserhalb
        var rest = a.Where(e => e.Key != KnopfAnordnung.Knopf.Handlung).ToDictionary(e => e.Key, e => e.Value);
        var p = KnopfAnordnung.NaechsteErlaubte(rest, KnopfAnordnung.Knopf.Handlung, a[KnopfAnordnung.Knopf.Handlung] with { X = 600, Y = 700, Prozent = 150 }, gross);
        Assert.NotNull(p);
        a[KnopfAnordnung.Knopf.Handlung] = p.Value;
        var gemerkt = new Dictionary<string, Dictionary<KnopfAnordnung.Knopf, KnopfAnordnung.Gemerkt>>
        {
            ["hoch"] = a.ToDictionary(e => e.Key, e => KnopfAnordnung.Merken(e.Value, gross) with { Prozent = 150 }),
        };
        using (KnopfAnordnung.FuerTests(gemerkt))
        {
            var klein = new Sticks.Bereich(200, 300, 60, 0);
            var app = KnopfAnordnung.Wirksam(klein, default, out var appPasstNicht);
            var hud = Handy();
            Assert.Equal(app is null, hud.Eigene(klein) is null);
            Assert.Equal(appPasstNicht, hud.PasstNicht);
            Assert.True(appPasstNicht);
        }
    }
}
