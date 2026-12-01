using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Media;
using Lernplattform.Design;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using Lernplattform.Views;
using static Lernplattform.Core.Spiel.SpielDaten;
using static Lernplattform.Spiel.Tafel.Bau;

namespace Lernplattform.Spiel.Tafel;

/// <summary>
/// Weisung P12-498 Punkt 3 (Bild 2 aus P12-318, von Nico frei): Code-Luecke. Der Code steht in Festbreitenschrift mit
/// Zeilennummern, die Marken <c>[[n]]</c> erscheinen als <c>[n]</c>. Je Luecke eine Reihe Knoepfe, die gewaehlte Antwort
/// ist hervorgehoben. Lange Zeilen brechen um, die Fortsetzung bleibt unter dem Text der Zeile eingerueckt (Entwurf 4a,
/// Empfehlung in P12-324, gilt bis Nicos Antwort). Bedienung PC = Handy, nur Tippen. Screenreader: jede Codezeile mit
/// Nummer, jeder Knopf mit Luecke, Zeile und „gewählt“.
/// </summary>
public sealed class LueckeBrett : Brett
{
    private readonly List<string> _code;
    private readonly List<PyObjekt> _luecken;
    private readonly string?[] _wahl;

    public LueckeBrett(PyObjekt auftrag, PyObjekt inhalt) : base(auftrag, inhalt)
    {
        _code = [.. Liste(auftrag["code"]).Select(Py.Str)];
        _luecken = [.. Liste(auftrag["luecken"]).Select(Objekt)];
        _wahl = new string?[_luecken.Count];
        Malen();
    }

    public override bool Fertig => _wahl.All(w => w is not null);

    public override object? Antwort => _wahl.Select(w => (object?)w).ToList();

    /// <summary>Zeile (ab 1), in der die Marke der Luecke steht.</summary>
    private int ZeileVon(int luecke) => _code.FindIndex(z => Aufgabenformen.Marken(z).Contains(luecke)) + 1;

    /// <summary>Zeichen, an denen eine lange Codezeile bevorzugt umbricht (nach dem Zeichen).</summary>
    private const string Umbruchstellen = "(,.;";

    /// <summary>Text einer Codezeile zum Zeigen: Marken als [n], unsichtbare Umbruchstellen nach ( , . ;</summary>
    internal static string Anzeige(string zeile)
    {
        var text = System.Text.RegularExpressions.Regex.Replace(zeile, @"\[\[(\d+)\]\]", "[$1]");
        var sb = new System.Text.StringBuilder(text.Length + 8);
        foreach (var c in text)
        {
            sb.Append(c);
            if (Umbruchstellen.Contains(c))
            {
                sb.Append('​');
            }
        }
        return sb.ToString();
    }

    /// <summary>Text einer Codezeile fuer den Screenreader: Marken als „Lücke n“.</summary>
    internal static string Vorlesen(string zeile) =>
        System.Text.RegularExpressions.Regex.Replace(zeile.Trim(), @"\[\[(\d+)\]\]", "Lücke $1");

    private static TextBlock Mono(string text, string farbe = "text")
    {
        var c = new TextBlock { Text = text, FontFamily = Festbreite.Schrift, FontSize = 13 * Schrift.Faktor, TextWrapping = TextWrapping.Wrap };
        c.Farbe(TextBlock.ForegroundProperty, "Pinsel." + farbe);
        return c;
    }

    private Control Code()
    {
        var zeilen = new StackPanel { Spacing = 2 };
        var groesse = 13 * Schrift.Faktor;
        var zeichen = Festbreite.Zeichenbreite(groesse);
        var nummernBreite = Festbreite.Breite(_code.Count.ToString(System.Globalization.CultureInfo.InvariantCulture) + " ", groesse);
        for (var i = 0; i < _code.Count; i++)
        {
            var zeile = _code[i];
            var einzug = zeile.Length - zeile.TrimStart(' ').Length;
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("Auto,Auto,*") };
            var nr = Mono((i + 1).ToString(System.Globalization.CultureInfo.InvariantCulture), "muted");
            nr.Width = nummernBreite;
            nr.TextWrapping = TextWrapping.NoWrap;
            // Haengender Einzug: der Einzug ist eine eigene Spalte, umgebrochene Teile bleiben unter dem Text der Zeile
            var abstand = new Border { Width = Math.Min(einzug, 8) * zeichen };
            var text = Mono(Anzeige(zeile.TrimStart(' ')));
            Grid.SetColumn(abstand, 1);
            Grid.SetColumn(text, 2);
            g.Children.Add(nr);
            g.Children.Add(abstand);
            g.Children.Add(text);
            AutomationProperties.SetName(g, "Zeile " + (i + 1) + ": " + Vorlesen(zeile));
            zeilen.Children.Add(g);
        }
        return Flaeche(zeilen, "card_alt", "border", ecken: 10, innen: new Thickness(12, 12));
    }

    protected override IEnumerable<Control?> Bauen()
    {
        yield return Code();
        for (var l = 0; l < _luecken.Count; l++)
        {
            var nummer = l + 1;
            var zeile = ZeileVon(nummer);
            var richtig = Py.Str(_luecken[l]["antwort"]);
            var knoepfe = new List<Control?>();
            foreach (var option in Liste(_luecken[l]["optionen"]).Select(Py.Str))
            {
                var gewaehlt = _wahl[l] == option;
                var art = !Gesperrt ? (gewaehlt ? "primary" : "ghost")
                    : option == richtig ? "success" : gewaehlt ? "danger" : "ghost";
                var index = l;
                var wert = option;
                var knopf = Knopf(option, Gesperrt ? null : () => { _wahl[index] = wert; Malen(); }, art, 40);
                var zustand = Gesperrt ? (option == richtig ? ", richtig" : gewaehlt ? ", gewählt, falsch" : "") : gewaehlt ? ", gewählt" : "";
                AutomationProperties.SetName(knopf, "Lücke " + nummer + ", Zeile " + zeile + ": " + option + zustand);
                knoepfe.Add(knopf);
            }
            yield return Stapel(6, [T("Lücke " + nummer + " (Zeile " + zeile + ")", 13, "text_dim", true), Reihe(knoepfe)]);
        }
    }
}
