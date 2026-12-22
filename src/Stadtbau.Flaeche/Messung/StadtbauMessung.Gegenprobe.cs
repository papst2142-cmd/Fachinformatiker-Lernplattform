using Stadtbau.Core;
using Stadtbau.Oberflaeche;

namespace Stadtbau.Messung;

/// <summary>
/// Gegenprobe, dass die Layoutpruefung im echten Fenster (echte Schrift, echte Masse) echte Fehler findet: ein Dialog mit eingebauten
/// Fehlern muss jede Art melden, derselbe ohne Fehler keine. Das Werkzeug gibt es nur fuer PC und Tablet (Nico 22.12.2026); die
/// Layoutpruefung selbst laeuft in den Groessen aus <see cref="Groessen"/>.
/// </summary>
public static partial class StadtbauMessung
{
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
