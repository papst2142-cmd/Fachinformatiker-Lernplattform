using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau.Messung;

/// <summary>
/// Welle S 0.58.0 (Weisung P12-298, Sammelliste 377 bis 379), je Bedienweg Maus, Finger und Screenreader (Aufruf ueber die
/// Automation):
/// <list type="bullet">
/// <item>377: die Anzeige „Grenzen n %“ unten rechts klappt auf und zu; der Knopf nennt immer den groessten Anteil (rot, wenn ueber der
/// Grenze) und steht in jeder Groesse ganz im Bild und nie auf den Knoepfen.</item>
/// <item>378: in der Kopfzeile ist „Spiel“ ein Bereich; seine drei Seiten stehen nur dort daneben, jede ist mit einem Tippen da, und
/// „Spiel“ kommt auf die zuletzt gewaehlte Seite zurueck.</item>
/// <item>379: die Knoepfe unten im Bild sind eine Zeile; jedes Menue zeigt alle seine Eintraege, ein Eintrag schliesst es; das Maßband
/// steht nach der Wahl im Knopf; Taste L wirkt ohne Menue. Verdeckte Flaeche der Karte als Messwert je Groesse.</item>
/// </list>
/// </summary>
public static partial class StadtbauMessung
{
    private static readonly string[] Bedienwege = ["Maus", "Finger", "Screenreader"];

    private static async Task DrueckenAsync(Hauptansicht a, Button knopf, string weg)
    {
        if (weg == "Screenreader")
        {
            if (Aufruf(knopf) is { } aufruf)
            {
                aufruf.Invoke();
            }
            await BildAsync(a);
            return;
        }
        var mitte = new Point(knopf.Bounds.Width / 2, knopf.Bounds.Height / 2);
        await AntippbarAsync(a, knopf);
        new Zeiger(weg == "Maus" ? PointerType.Mouse : PointerType.Touch).Klick(knopf, mitte);
        await BildAsync(a);
    }

    /// <summary>Wie ein Mensch: erst tippen, wenn der Knopf (z. B. in einem eben geoeffneten Menue) im Bild steht.</summary>
    private static async Task AntippbarAsync(Hauptansicht a, Control knopf)
    {
        for (var i = 0; i < 10 && knopf.Bounds.Width <= 0; i++)
        {
            await BildAsync(a);
        }
    }

    /// <summary>Anteil der Karte (Raster 4 Punkte) unter Knopfleiste, Ebenen, Grenzen und Kamera-Karte in Prozent.</summary>
    private static double VerdecktProzent(Hauptansicht a)
    {
        var karte = a.Karte;
        var rects = new List<Rect>();
        foreach (var c in a.LeisteKnoepfe.Append<Control?>(a.EbenenListe).Append(a.GrenzLeiste))
        {
            if (c is { IsEffectivelyVisible: true } && c.TranslatePoint(new Point(0, 0), karte) is { } p)
            {
                rects.Add(new Rect(p, c.Bounds.Size));
            }
        }
        long alle = 0, unter = 0;
        for (var y = 2.0; y < karte.Bounds.Height; y += 4)
        {
            for (var x = 2.0; x < karte.Bounds.Width; x += 4)
            {
                alle++;
                unter += rects.Any(r => r.Contains(new Point(x, y))) ? 1 : 0;
            }
        }
        return 100.0 * unter / Math.Max(1, alle);
    }

    private static async Task Leiste379Async(Hauptansicht a, IFenster? f)
    {
        a.NeuAnlegen("Starttest Leiste", null);
        await a.AussenGeprueft;
        await a.GrenzenLiveFertig;
        a.ReiterZeigen(innen: false);

        // ---- 379: eine Zeile, Menues, aktiver Modus, Einklappen ----
        foreach (var (name, b, h) in Groessen)
        {
            await GroesseAsync(a, f, b, h);
            a.Karte.Einpassen();
            await BildAsync(a);
            var knoepfe = a.LeisteKnoepfe;
            var oben = knoepfe.Select(k => Math.Round(k.TranslatePoint(default, a)?.Y ?? -1)).Distinct().Count();
            var hoehe = knoepfe.Max(k => k.Bounds.Height);
            Messwerte.Notiere(string.Create(Inv, $"Leiste 379 {name}: {knoepfe.Count} Knoepfe, Hoehe {hoehe:F0}, verdeckt {VerdecktProzent(a):F1} %"));
            if (knoepfe.Count != 6 || oben != 1 || hoehe > 50)
            {
                Fund(string.Create(Inv, $"Leiste 379 {name}: {knoepfe.Count} statt 6 Knoepfe, {oben} Zeilen, Hoehe {hoehe:F0} (hoechstens 50)"));
            }
        }
        var waehlen = a.LeisteMenues.First(m => m.Value.Children.Contains(a.MehrereKnopf)).Key;
        var anzeigen = a.LeisteMenues.First(m => m.Value.Children.Contains(a.WaermeKnopf)).Key;
        var menues = new Dictionary<Button, Button[]>
        {
            [waehlen] = [a.MehrereKnopf, a.MassbandKnopf, a.NotizKnopf, a.PlaetzeKnopf, a.NamenKnopf],
            [anzeigen] = [a.EbenenKnopf, a.WaermeKnopf, a.StadtteileKnopf],
        };
        foreach (var weg in Bedienwege)
        {
            foreach (var (menue, eintraege) in menues)
            {
                var name = AutomationProperties.GetName(menue);
                await DrueckenAsync(a, menue, weg);
                var fehlt = eintraege.Where(e => !e.IsEffectivelyVisible || !a.LeisteMenues[menue].IsLogicalAncestorOf(e)).Select(e => AutomationProperties.GetName(e)).ToList();
                if (a.Fuss.Offen != menue || fehlt.Count > 0)
                {
                    Fund($"Leiste 379 {weg}: Menue \"{name}\" offen {a.Fuss.Offen == menue}, fehlt: {string.Join(", ", fehlt)}");
                }
                await DrueckenAsync(a, menue, weg);
                if (a.Fuss.Offen is not null)
                {
                    Fund($"Leiste 379 {weg}: zweiter Tipp schliesst \"{name}\" nicht");
                }
            }
            // Massband aus dem Menue: Menue zu, Modus im Knopf
            await DrueckenAsync(a, waehlen, weg);
            await DrueckenAsync(a, a.MassbandKnopf, weg);
            var text = AutomationProperties.GetName(waehlen);
            if (!a.Karte.MassbandAn || a.Fuss.Offen is not null || text != Texte.Massband)
            {
                Fund($"Leiste 379 {weg}: Massband an {a.Karte.MassbandAn}, Menue offen {a.Fuss.Offen is not null}, Knopf \"{text}\"");
            }
            if (a.Karte.MassbandAn)
            {
                a.MassbandUmschalten();
            }
            await BildAsync(a);
            a.TasteFuerTests(Key.L);
            await BildAsync(a);
            if (!a.Karte.MassbandAn)
            {
                Fund($"Leiste 379 {weg}: Taste L schaltet das Massband ohne Menue nicht ein");
            }
            else
            {
                a.MassbandUmschalten();
            }
        }

        // ---- 377: „Grenzen“ auf- und zuklappen, ganz im Bild, nie auf den Knoepfen ----
        if (!a.GrenzenEingeklappt)
        {
            a.GrenzenKlappen(true);
        }
        foreach (var weg in Bedienwege)
        {
            foreach (var zu in new[] { false, true })
            {
                await DrueckenAsync(a, a.GrenzKlappKnopf, weg);
                var kopf = AutomationProperties.GetName(a.GrenzKlappKnopf) ?? "";
                var rotRichtig = a.GrenzenLiveStand is not { } g || a.GrenzKopfRot == (g.Anteil > 1);
                if (a.GrenzenEingeklappt != zu || !kopf.Contains('%', StringComparison.Ordinal) || !rotRichtig)
                {
                    Fund($"Grenzen 377 {weg}: eingeklappt {a.GrenzenEingeklappt} statt {zu}, Knopf \"{kopf}\", rot richtig {rotRichtig}");
                }
                foreach (var (name, b, h) in Groessen)
                {
                    await GroesseAsync(a, f, b, h);
                    await BildAsync(a);
                    var karte = a.Karte.RechteckIn(a) ?? default;
                    var anzeige = a.GrenzLeiste.RechteckIn(a) ?? default;
                    var drauf = a.LeisteKnoepfe.Where(k => k.RechteckIn(a) is { } r && r.Intersects(anzeige)).Select(k => AutomationProperties.GetName(k)).ToList();
                    Messwerte.Notiere(string.Create(Inv, $"Grenzen 377 {weg} {name} {(zu ? "zu" : "auf")}: {anzeige}, verdeckt {VerdecktProzent(a):F1} %"));
                    if (anzeige.Width <= 0 || drauf.Count > 0 || anzeige.Right > karte.Right + 0.5 || anzeige.Bottom > karte.Bottom + 0.5 || anzeige.Y < karte.Y)
                    {
                        Fund(string.Create(Inv, $"Grenzen 377 {weg} {name}: {anzeige} nicht ganz im Bild {karte} oder auf {string.Join(", ", drauf)}"));
                    }
                }
            }
        }

        // ---- 378: Bereich „Spiel“ ----
        var stadtX = KopfKnopf(a, Texte.Draufsicht).TranslatePoint(default, a);
        var entwerfen = KopfKnopf(a, Texte.GebaeudeEntwerfen).TranslatePoint(default, a);
        var spiel = KopfKnopf(a, Texte.SpielMenue).TranslatePoint(default, a);
        if (stadtX is null || entwerfen is null || spiel is null || !(stadtX.Value.X < entwerfen.Value.X && entwerfen.Value.X < spiel.Value.X))
        {
            Fund($"Spiel 378: Reihenfolge Stadt {stadtX} < Entwerfen {entwerfen} < Spiel {spiel} falsch");
        }
        foreach (var weg in Bedienwege)
        {
            a.ReiterZeigen(innen: false);
            await BildAsync(a);
            if (a.SpielRahmen.IsEffectivelyVisible)
            {
                Fund($"Spiel 378 {weg}: die Seiten des Bereichs „Spiel“ stehen auch bei der Stadt");
            }
            await DrueckenAsync(a, KopfKnopf(a, Texte.SpielMenue), weg);
            var seiten = Hauptansicht.SpielSeiten.Where(s => KopfKnopf(a, s).IsEffectivelyVisible && a.SpielRahmen.IsLogicalAncestorOf(KopfKnopf(a, s))).ToList();
            if (!a.GeschichteOffen || seiten.Count != 3)
            {
                Fund($"Spiel 378 {weg}: Bereich offen {a.GeschichteOffen}, Seiten {string.Join(", ", seiten)}");
            }
            foreach (var s in new[] { Texte.Spielgeschichte, Texte.Quests, Texte.Questgeber })
            {
                await DrueckenAsync(a, KopfKnopf(a, s), weg);
                await BildAsync(a);
                if (!(s == Texte.Spielgeschichte ? a.QuestSeite is null : a.QuestSeite == s))
                {
                    Fund($"Spiel 378 {weg}: Seite {s} nicht gewaehlt ({a.QuestSeite})");
                }
            }
            a.ReiterZeigen(innen: false);
            await BildAsync(a);
            await DrueckenAsync(a, KopfKnopf(a, Texte.SpielMenue), weg);
            if (a.QuestSeite != Texte.Questgeber)
            {
                Fund($"Spiel 378 {weg}: „Spiel“ kommt nicht auf die zuletzt gewaehlte Seite zurueck ({a.QuestSeite})");
            }
            await DrueckenAsync(a, KopfKnopf(a, Texte.Spielgeschichte), weg);
        }
        a.ReiterZeigen(innen: false);
        await BildAsync(a);
    }
}
