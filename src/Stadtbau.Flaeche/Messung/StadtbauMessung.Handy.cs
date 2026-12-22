using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau.Messung;

/// <summary>
/// Handy: jeder Bereich in Handy-Groesse (hoch, quer, die kleinste mit 640 x 320) und im schmalen Fenster, mit zugeklappten Spalten und mit „Stücke“ und „Auswahl“ offen, durch die
/// Layoutpruefung. Bis S 0.83.0 pruefte der Start-Test am Handy nur die leere Karte. Dazu die Gegenprobe, dass die Layoutpruefung in
/// diesem Fenster echte Fehler findet: ein Dialog mit eingebauten Fehlern muss jede Art melden, derselbe ohne Fehler keine.
/// </summary>
public static partial class StadtbauMessung
{
    private static readonly (string Name, double B, double H)[] HandyGroessen = [("hoch 412x915", 412, 915), ("quer 780x360", 780, 360), ("quer 640x320", 640, 320), ("schmal 1100x700", 1100, 700)];

    private static async Task HandyAsync(Hauptansicht a, IFenster? f)
    {
        await LayoutGegenprobeAsync(a);
        a.NeuAnlegen("Starttest Handy", null);
        await a.AussenGeprueft;
        foreach (var bereich in new[] { Texte.Draufsicht, Texte.Innenraeume, Texte.GebaeudeEntwerfen, Texte.Spielgeschichte, Texte.Quests, Texte.Questgeber })
        {
            if (bereich == Texte.Innenraeume)
            {
                a.OrtOeffnen("elektromarkt");
                await a.Geprueft;
            }
            else
            {
                Klicken(KopfKnopf(a, bereich));
            }
            await BildAsync(a);
            foreach (var (name, b, h) in HandyGroessen)
            {
                await GroesseAsync(a, f, b, h);
                var wo = "Handy " + name + " " + bereich;
                Layout(a, wo, b < Hauptansicht.KleinUnter ? a.Zusammenhang.Schiebbar : null);
                if (bereich == Texte.Innenraeume && a.Flaeche.Einpassfehler is { } fehler)
                {
                    Fund(wo + ": der Raum steht nicht ganz im Bild (" + fehler + ")");
                }
                foreach (var spalte in new[] { a.SpaltenKnoepfe.Stuecke, a.SpaltenKnoepfe.Auswahl }.Where(k => k.IsEffectivelyVisible))
                {
                    Klicken(spalte);
                    await BildAsync(a);
                    Layout(a, wo + " " + AutomationProperties.GetName(spalte) + " offen");
                    Klicken(spalte);
                    await BildAsync(a);
                }
            }
            await GroesseAsync(a, f, Groessen[0].B, Groessen[0].H);
        }
        Klicken(KopfKnopf(a, Texte.Draufsicht));
        await BildAsync(a);
    }

    /// <summary>Gegenprobe der Layoutpruefung im echten Fenster (echte Schrift, echte Masse).</summary>
    private static async Task LayoutGegenprobeAsync(Hauptansicht a)
    {
        const string Lang = "Verkehrsberuhigungsmaßnahme";
        static Button Knopf(string text) => Schrift.Knopf(text).Vorlese(text);
        static StackPanel Reihe(params Control[] teile)
        {
            var r = new StackPanel { Spacing = 8 };
            foreach (var t in teile)
            {
                r.Children.Add(t);
            }
            return r;
        }
        var ohneName = new Button { Content = new Border { Width = 20, Height = 20 } };
        var faelle = new (string Kennung, Func<Control> Falsch)[]
        {
            ("Wort getrennt: ", () => new TextBlock { Text = Lang, TextWrapping = TextWrapping.Wrap, Width = 60 }),
            ("abgeschnitten: ", () => new TextBlock { Text = Lang, TextWrapping = TextWrapping.NoWrap, Width = 60 }),
            ("ragt ueber den Rand: ", () => { var k = Knopf(Lang); k.Margin = new Thickness(a.Bounds.Width, 0, -a.Bounds.Width, 0); return k; }),
            ("Knopf ragt aus der Karte: ", () => { var k = Knopf(Lang); k.Margin = new Thickness(-60, 0, 60, 0); return k; }),
            ("ragt aus dem Kasten: ", () => new TextBlock { Text = Lang, Margin = new Thickness(-80, 0, 80, 0) }),
        };
        async Task<List<string>> PruefenAsync(Control inhalt)
        {
            var zu = Dialog.Zeigen("Gegenprobe", inhalt, Dialog.Ok);
            await BildAsync(a);
            var funde = Layoutpruefung.Pruefe(a);
            Dialog.AlleSchliessen();
            await zu;
            await BildAsync(a);
            return funde;
        }
        var richtig = await PruefenAsync(Reihe(new TextBlock { Text = Lang }, Knopf(Lang)));
        if (richtig.Count > 0)
        {
            Fund("Layout Gegenprobe: ein Dialog ohne Fehler meldet " + string.Join(" | ", richtig));
        }
        var gefunden = 0;
        foreach (var (kennung, falsch) in faelle)
        {
            var funde = await PruefenAsync(Reihe(falsch()));
            if (funde.Any(x => x.StartsWith(kennung, StringComparison.Ordinal)))
            {
                gefunden++;
            }
            else
            {
                Fund("Layout Gegenprobe: \"" + kennung.Trim() + "\" wird nicht gefunden (Pruefung taugt nicht), gemeldet: " + string.Join(" | ", funde));
            }
        }
        var namen = await PruefenAsync(Reihe(ohneName));
        gefunden += namen.Count > 0 ? 1 : 0;
        if (namen.Count == 0)
        {
            Fund("Layout Gegenprobe: ein Knopf ohne Namen wird nicht gefunden (Pruefung taugt nicht)");
        }
        Messwerte.Notiere("Layout Gegenprobe: " + gefunden.ToString(Inv) + " von " + (faelle.Length + 1).ToString(Inv) + " eingebauten Fehlern gefunden, ohne Fehler " + richtig.Count.ToString(Inv) + " Funde");
    }
}
