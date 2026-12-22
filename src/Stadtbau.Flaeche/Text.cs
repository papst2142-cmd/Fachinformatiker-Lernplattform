namespace Stadtbau.Bausteine;

/// <summary>Breite und Zeilenmass eines Textes; liefert Godot, in Tests eine feste Tabelle.</summary>
public interface ITextmesser
{
    double Breite(string text, Typeface schrift, double groesse);

    /// <summary>Hoehe einer Zeile und Abstand der Grundlinie von oben.</summary>
    (double Hoehe, double Grundlinie) Zeile(Typeface schrift, double groesse);
}

public static class Textmesser
{
    /// <summary>Der Messer des laufenden Programms (gesetzt, bevor das erste Element entsteht).</summary>
    public static ITextmesser Aktuell { get; set; } = new Fest();

    /// <summary>Feste Masse ohne Schriftdatei (Tests): 0,5 je Zeichen, Zeile 1,172 wie Roboto.</summary>
    private sealed class Fest : ITextmesser
    {
        public double Breite(string text, Typeface schrift, double groesse) => text.Length * groesse * (schrift.Fett ? 0.53 : 0.5);

        public (double Hoehe, double Grundlinie) Zeile(Typeface schrift, double groesse) => (groesse * 1.171875, groesse * 0.927734375);
    }
}

/// <summary>Eine Zeile eines umbrochenen Textes.</summary>
public readonly record struct Textzeile(int Von, int Laenge, string Text, double Breite, bool Gekuerzt = false);

/// <summary>Umbruch an Leerzeichen, weichen Trennstellen (Breite null) und Bindestrichen; ein zu langes Wort bricht am Zeichen.</summary>
public static class Umbruch
{
    public static List<Textzeile> Zeilen(string text, Typeface schrift, double groesse, double breite, TextWrapping umbruch,
        TextTrimming kuerzen = TextTrimming.None, int hoechstens = 0)
    {
        var aus = new List<Textzeile>();
        var m = Textmesser.Aktuell;
        double B(int von, int laenge) => laenge <= 0 ? 0 : m.Breite(text.Substring(von, laenge).TrimEnd(' '), schrift, groesse);
        var start = 0;
        while (start <= text.Length)
        {
            var ende = text.IndexOf('\n', start);
            var absatzEnde = ende < 0 ? text.Length : ende;
            var inhaltEnde = absatzEnde > start && text[absatzEnde - 1] == '\r' ? absatzEnde - 1 : absatzEnde;
            if (umbruch == TextWrapping.NoWrap || double.IsInfinity(breite) || B(start, inhaltEnde - start) <= breite + 0.01)
            {
                aus.Add(Neu(start, inhaltEnde - start));
            }
            else
            {
                var von = start;
                while (von < inhaltEnde)
                {
                    var gut = von;
                    for (var i = Naechste(von); ; i = Naechste(i))
                    {
                        if (B(von, i - von) > breite + 0.01)
                        {
                            break;
                        }
                        gut = i;
                        if (i >= inhaltEnde)
                        {
                            break;
                        }
                    }
                    if (gut == von)
                    {
                        // das Wort allein ist zu lang: so viele Zeichen wie passen, mindestens eins
                        gut = von + 1;
                        while (gut < inhaltEnde && B(von, gut + 1 - von) <= breite + 0.01)
                        {
                            gut++;
                        }
                    }
                    aus.Add(Neu(von, gut - von));
                    von = gut;
                }
                int Naechste(int ab)
                {
                    for (var i = ab; i < inhaltEnde; i++)
                    {
                        if (text[i] is ' ' or '\u200B' or '-' or '\u2013' or '/' && i + 1 < inhaltEnde && i >= ab)
                        {
                            var j = i + 1;
                            while (j < inhaltEnde && text[j] == ' ')
                            {
                                j++;
                            }
                            return j;
                        }
                    }
                    return inhaltEnde;
                }
            }
            if (ende < 0)
            {
                break;
            }
            start = ende + 1;
        }
        var kappen = hoechstens > 0 && aus.Count > hoechstens;
        if (kappen)
        {
            aus.RemoveRange(hoechstens, aus.Count - hoechstens);
        }
        if (kuerzen == TextTrimming.CharacterEllipsis && !double.IsInfinity(breite))
        {
            for (var i = 0; i < aus.Count; i++)
            {
                var z = aus[i];
                if (z.Breite > breite + 0.01 || (kappen && i == aus.Count - 1))
                {
                    var t = z.Text;
                    while (t.Length > 0 && m.Breite(t.TrimEnd() + "…", schrift, groesse) > breite)
                    {
                        t = t[..^1];
                    }
                    t = t.TrimEnd() + "…";
                    aus[i] = new Textzeile(z.Von, z.Laenge, t, m.Breite(t, schrift, groesse), true);
                }
            }
        }
        return aus;

        Textzeile Neu(int von, int laenge)
        {
            var t = text.Substring(von, laenge);
            return new Textzeile(von, laenge, t.TrimEnd(' ').Replace("\u200B", "", StringComparison.Ordinal), B(von, laenge));
        }
    }
}

/// <summary>Fertig gemessener Text zum Zeichnen auf einer Flaeche.</summary>
public sealed class FormattedText
{
    private Typeface _schrift;
    private readonly double _groesse;
    private double _hoechstBreite = double.PositiveInfinity;
    private List<Textzeile>? _zeilen;

    public FormattedText(string text, System.Globalization.CultureInfo kultur, FlowDirection richtung, Typeface schrift, double groesse, IBrush? farbe)
    {
        (Text, _schrift, _groesse, Farbe) = (text, schrift, groesse, farbe);
    }

    public string Text { get; }
    public Typeface Schrift => _schrift;
    public double Groesse => _groesse;
    public IBrush? Farbe { get; private set; }
    public TextAlignment TextAlignment { get; set; }
    public TextTrimming Trimming { get; set; }
    public int MaxLineCount { get; set; }

    public double MaxTextWidth
    {
        get => _hoechstBreite;
        set
        {
            _hoechstBreite = value;
            _zeilen = null;
        }
    }

    public double MaxTextHeight { get; set; } = double.PositiveInfinity;

    public IReadOnlyList<Textzeile> Zeilen =>
        _zeilen ??= Umbruch.Zeilen(Text, _schrift, _groesse, _hoechstBreite, TextWrapping.Wrap, Trimming, MaxLineCount);

    public double Width => Zeilen.Max(z => z.Breite);
    public double WidthIncludingTrailingWhitespace => Zeilen.Max(z => Textmesser.Aktuell.Breite(z.Text, _schrift, _groesse));
    public double Height => Zeilen.Count * Textmesser.Aktuell.Zeile(_schrift, _groesse).Hoehe;

    public void SetFontWeight(FontWeight fett)
    {
        _schrift = _schrift with { Weight = fett };
        _zeilen = null;
    }

    public void SetForegroundBrush(IBrush? farbe) => Farbe = farbe;
}
