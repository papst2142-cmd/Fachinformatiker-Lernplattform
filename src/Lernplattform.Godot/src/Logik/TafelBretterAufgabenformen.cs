using System.Globalization;
using Lernplattform.Core.Daten;
using Lernplattform.Core.Spiel;
using static Lernplattform.Core.Spiel.SpielDaten;
using static Lernplattform.GodotTeil.TafelModell.Bau;

namespace Lernplattform.GodotTeil.TafelModell;

/// <summary>
/// Eine Codezeile in Festbreitenschrift mit Nummer (Weisung P12-504, Nico 1a): lange Zeilen brechen nur nach ( , . oder
/// einem Leerzeichen um (<see cref="Aufgabenformen.Teilstuecke"/>), nie im Wort; die Fortsetzung steht unter dem Text der
/// Zeile (haengender Einzug). Wird es eng, schrumpft erst der Einzug (bis auf ein halbes Zeichen je Leerzeichen, damit der
/// Aufbau sichtbar bleibt); passt dann das laengste Stueck aller Zeilen nicht, wird die Schrift dieses Codes kleiner (wie
/// <see cref="TafelText"/> beim laengsten Wort).
/// </summary>
public sealed class CodeZeile : Control
{
    private readonly List<string> _stuecke;
    private readonly int _einzug;
    private readonly int _vorne;
    private readonly int _laengstes;
    private readonly int _groessterEinzug;

    /// <summary>Kleinster Einzug je Leerzeichen (Zeichen), wenn es eng wird; so bleibt der Aufbau des Codes sichtbar.</summary>
    public const double MinEinzug = 0.5;

    /// <param name="zeile">Codezeile wie im Inhalt (Marken [[n]], Einzug mit Leerzeichen).</param>
    /// <param name="nummer">Zeilennummer (ab 1).</param>
    /// <param name="masse">Masse des ganzen Blocks (<see cref="Masse"/>): gleiche Spalten und Schrift fuer alle Zeilen.</param>
    public CodeZeile(string zeile, int nummer, (int Stellen, int Laengstes, int Einzug) masse)
    {
        Nummer = nummer.ToString(CultureInfo.InvariantCulture);
        _einzug = Math.Min(Aufgabenformen.Einzug(zeile), 8);
        _stuecke = Aufgabenformen.Teilstuecke(Aufgabenformen.Anzeige(zeile).TrimStart(' '));
        _vorne = masse.Stellen + 1;
        _laengstes = Math.Max(1, masse.Laengstes);
        _groessterEinzug = masse.Einzug;
        Name = "Zeile " + nummer + ": " + Aufgabenformen.Vorlesen(zeile);
    }

    public string Nummer { get; }

    public string Vordergrund { get; set; } = "text";

    public string NummerPinsel { get; set; } = "muted";

    /// <summary>Schriftgroesse nach dem letzten Messen.</summary>
    public double Groesse { get; private set; }

    /// <summary>Die Zeilen nach dem Umbruch (Text ohne Nummer und Einzug).</summary>
    public IReadOnlyList<string> Umbrochen { get; private set; } = [];

    /// <summary>Breite eines Zeichens nach dem Messen (Festbreite) und Beginn des Textes in Zeichen.</summary>
    public double Zeichen { get; private set; }

    public double TextAb => (_vorne + Abstand) * Zeichen;

    private double Abstand { get; set; }

    public static double Hoehe(double groesse) => Math.Ceiling(groesse * 1.35);

    /// <summary>
    /// Wie MeasureOverride der App: <paramref name="anteil"/> = Zeichenbreite/Schriftgroesse der Festbreitenschrift.
    /// Gibt die gebrauchte Groesse zurueck.
    /// </summary>
    public (double Breite, double Hoehe) Messen(double verfuegbar, double anteil)
    {
        var basis = 13 * Schrift.Faktor;
        var breite = double.IsInfinity(verfuegbar) ? (_vorne + _einzug + _stuecke.Sum(s => s.Length)) * anteil * basis : verfuegbar;
        var noetig = _vorne + _laengstes + (MinEinzug * _groessterEinzug);
        var groesse = basis;
        if (noetig * anteil * basis > breite)
        {
            groesse = Math.Max(1, breite / (noetig * anteil) * 0.999);
        }
        Groesse = groesse;
        Zeichen = anteil * groesse;
        var spalten = breite / Zeichen;
        var einheit = _groessterEinzug == 0 ? 1 : Math.Clamp((spalten - _vorne - _laengstes) / _groessterEinzug, MinEinzug, 1);
        Abstand = _einzug * einheit;
        var platz = Math.Max(1, (int)Math.Floor(spalten - _vorne - Abstand + 1e-9));
        var zeilen = new List<string>();
        var jetzt = "";
        foreach (var stueck in _stuecke)
        {
            if (jetzt.Length > 0 && (jetzt + stueck).TrimEnd(' ').Length > platz)
            {
                zeilen.Add(jetzt.TrimEnd(' '));
                jetzt = "";
            }
            jetzt += stueck;
        }
        zeilen.Add(jetzt.TrimEnd(' '));
        Umbrochen = zeilen;
        var genutzt = zeilen.Max(z => z.Length) + _vorne + Abstand;
        return (Math.Min(breite, genutzt * Zeichen), zeilen.Count * Hoehe(Groesse));
    }

    /// <summary>Stellen der Nummer, laengstes Stueck und groesster Einzug (hoechstens 8) fuer einen ganzen Block.</summary>
    public static (int Stellen, int Laengstes, int Einzug) Masse(IReadOnlyList<string> code) =>
        (code.Count.ToString(CultureInfo.InvariantCulture).Length, code.Select(Aufgabenformen.LaengstesStueck).DefaultIfEmpty(1).Max(),
            code.Select(z => Math.Min(Aufgabenformen.Einzug(z), 8)).DefaultIfEmpty(0).Max());
}

/// <summary>
/// Code-Luecke (Bild 2 aus P12-318, Nico frei; Umbruch Nico P12-504 1a). Der Code steht in Festbreitenschrift mit
/// Zeilennummern, die Marken <c>[[n]]</c> erscheinen als <c>[n]</c>. Je Luecke eine Reihe Knoepfe, die gewaehlte
/// Antwort ist hervorgehoben. Bedienung PC = Handy, nur Tippen. Screenreader: jede Codezeile mit Nummer, jeder
/// Knopf mit Luecke, Zeile und „gewählt“.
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

    /// <summary>Antwort einer Luecke (ab 0) waehlen, wie der Knopf.</summary>
    internal void Waehlen(int luecke, string option)
    {
        if (Gesperrt)
        {
            return;
        }
        _wahl[luecke] = option;
        Malen();
    }

    /// <summary>Zeile (ab 1), in der die Marke der Luecke steht.</summary>
    private int ZeileVon(int luecke) => _code.FindIndex(z => Aufgabenformen.Marken(z).Contains(luecke)) + 1;

    /// <summary>Der Codeblock (auch fuer andere Bretter): Zeilen mit Nummer im Kasten.</summary>
    internal static Control Codeblock(IReadOnlyList<string> code)
    {
        var masse = CodeZeile.Masse(code);
        var zeilen = new StackPanel { Spacing = 2 };
        for (var i = 0; i < code.Count; i++)
        {
            zeilen.Children.Add(new CodeZeile(code[i], i + 1, masse));
        }
        return Flaeche(zeilen, "card_alt", "border", ecken: 10, innen: new Thickness(12, 12));
    }

    protected override IEnumerable<Control?> Bauen()
    {
        yield return Codeblock(_code);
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
                knopf.Name = "Lücke " + nummer + ", Zeile " + zeile + ": " + option + zustand;
                knoepfe.Add(knopf);
            }
            yield return Stapel(6, [T("Lücke " + nummer + " (Zeile " + zeile + ")", 13, "text_dim", true), Reihe(knoepfe)]);
        }
    }
}

/// <summary>
/// Reihenfolge (Bild 1 aus P12-324, Nico frei, 2a: nur „Hoch“/„Runter“, kein Ziehen). Jeder Schritt steht mit seiner
/// Stelle in einer Karte; der zuletzt verschobene ist hervorgehoben („eben nach oben/unten verschoben“). Ab 160 %
/// Schrift stehen die Knoepfe unter dem Text. Start: <see cref="Aufgabenformen.Startfolge"/>.
/// </summary>
public sealed class ReihenfolgeBrett : Brett
{
    private readonly List<string> _folge;
    private int? _bewegt;
    private bool _nachOben;

    public ReihenfolgeBrett(PyObjekt auftrag, PyObjekt inhalt) : base(auftrag, inhalt)
    {
        var schritte = Liste(auftrag["schritte"]).Select(Py.Str).ToList();
        _folge = [.. Aufgabenformen.Startfolge(auftrag).Select(i => schritte[i])];
        Malen();
    }

    /// <summary>Jede Folge ist eine Antwort (die Schritte stehen immer alle da).</summary>
    public override bool Fertig => true;

    public override object? Antwort => _folge.Select(s => (object?)s).ToList();

    /// <summary>Schritt an Stelle <paramref name="stelle"/> (ab 0) um eins verschieben; am Rand nichts.</summary>
    internal void Verschieben(int stelle, bool hoch)
    {
        var ziel = hoch ? stelle - 1 : stelle + 1;
        if (Gesperrt || ziel < 0 || ziel >= _folge.Count)
        {
            return;
        }
        (_folge[stelle], _folge[ziel]) = (_folge[ziel], _folge[stelle]);
        _bewegt = ziel;
        _nachOben = hoch;
        Malen();
    }

    protected override IEnumerable<Control?> Bauen()
    {
        var loesung = Liste(Auftrag["schritte"]).Select(Py.Str).ToList();
        for (var i = 0; i < _folge.Count; i++)
        {
            var stelle = i;
            var schritt = _folge[i];
            var bewegt = !Gesperrt && _bewegt == i;
            var richtig = Gesperrt && loesung[i] == schritt;
            var (hinten, rand) = Gesperrt ? (richtig ? (Mix("card", "green", 0.14), "green") : (Mix("card", "red", 0.14), "red"))
                : bewegt ? (Mix("card_alt", "purple", 0.14), "purple") : ("card_alt", "border");
            var unter = Gesperrt
                ? T(richtig ? "an der richtigen Stelle" : "gehört an Stelle " + (loesung.IndexOf(schritt) + 1), 11, richtig ? "green" : "red")
                : bewegt ? T(_nachOben ? "eben nach oben verschoben" : "eben nach unten verschoben", 11, "purple") : null;
            var text = Stapel(2, [T((i + 1) + ". " + schritt, 14, "text", bewegt), unter]);
            Control inhalt = text;
            if (!Gesperrt)
            {
                var hoch = Knopf("Hoch", () => Verschieben(stelle, true), "ghost", 38);
                var runter = Knopf("Runter", () => Verschieben(stelle, false), "ghost", 38);
                hoch.Name = "Schritt " + (i + 1) + " nach oben: " + schritt;
                runter.Name = "Schritt " + (i + 1) + " nach unten: " + schritt;
                var knoepfe = Reihe(hoch, runter);
                inhalt = Schrift.Gross ? Stapel(6, [text, knoepfe]) : new NebenOderUnter(text, knoepfe);
            }
            var karte = Flaeche(inhalt, hinten, rand, ecken: 10, innen: new Thickness(12, 8), randBreite: Gesperrt ? 2 : 1);
            karte.Name = "Stelle " + (i + 1) + ": " + schritt + (bewegt ? (_nachOben ? ", eben nach oben verschoben" : ", eben nach unten verschoben") : "");
            yield return karte;
        }
    }
}

/// <summary>
/// Zeile markieren (Bild 2 aus P12-324, Nico frei): jede Codezeile ist eine Flaeche zum Antippen; markierte Zeilen sind
/// rot mit „markiert“, nochmal tippen hebt auf. Darunter steht, welche Zeilen markiert sind.
/// </summary>
public sealed class MarkierenBrett : Brett
{
    private readonly List<string> _zeilen;
    private readonly SortedSet<int> _markiert = [];

    public MarkierenBrett(PyObjekt auftrag, PyObjekt inhalt) : base(auftrag, inhalt)
    {
        _zeilen = [.. Liste(auftrag["zeilen"]).Select(Py.Str)];
        Malen();
    }

    public override bool Fertig => _markiert.Count > 0;

    public override object? Antwort => _markiert.Select(n => (object?)(long)n).ToList();

    /// <summary>Zeile (ab 1) markieren oder die Markierung aufheben.</summary>
    internal void Umschalten(int nummer)
    {
        if (Gesperrt)
        {
            return;
        }
        if (!_markiert.Remove(nummer))
        {
            _markiert.Add(nummer);
        }
        Malen();
    }

    /// <summary>„Markiert: 2 Zeilen (5 und 7)“ wie im Bild.</summary>
    internal static string Zusammenfassung(IReadOnlyCollection<int> markiert)
    {
        var liste = markiert.Select(n => n.ToString(CultureInfo.InvariantCulture)).ToList();
        return liste.Count switch
        {
            0 => "Markiert: keine Zeile",
            1 => "Markiert: 1 Zeile (" + liste[0] + ")",
            _ => "Markiert: " + liste.Count + " Zeilen (" + string.Join(", ", liste[..^1]) + " und " + liste[^1] + ")",
        };
    }

    protected override IEnumerable<Control?> Bauen()
    {
        var falsch = Gesperrt ? Liste(Auftrag["falsch"]).Select(z => (int)(long)z!).ToHashSet() : [];
        var masse = CodeZeile.Masse(_zeilen);
        var liste = new StackPanel { Spacing = 4 };
        for (var i = 0; i < _zeilen.Count; i++)
        {
            var nummer = i + 1;
            var an = _markiert.Contains(nummer);
            var g = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6 };
            g.Children.Add(new CodeZeile(_zeilen[i], nummer, masse));
            string? merk = Gesperrt ? (falsch.Contains(nummer) ? (an ? "gefunden" : "Fehler") : an ? "richtig" : null) : an ? "markiert" : null;
            var farbe = Gesperrt ? (falsch.Contains(nummer) == an ? "green" : "red") : "red";
            if (merk is not null)
            {
                var m = T(merk, 11, farbe, true);
                m.VerticalAlignment = VerticalAlignment.Center;
                Grid.SetColumn(m, 1);
                g.Children.Add(m);
            }
            var hervor = merk is not null;
            var flaeche = Flaeche(g, hervor ? Mix("card_alt", farbe, 0.16) : "card_alt", hervor ? farbe : "border",
                Gesperrt ? null : () => Umschalten(nummer), ecken: 6, innen: new Thickness(8, 4));
            flaeche.Name = "Zeile " + nummer + (merk is null ? ": " : ", " + merk + ": ") + Aufgabenformen.Vorlesen(_zeilen[i]);
            liste.Children.Add(flaeche);
        }
        yield return liste;
        yield return T(Zusammenfassung(_markiert), 13, "text_dim");
    }
}

/// <summary>
/// Tabelle ausfuellen (Bild 3 aus P12-324, Nico frei, 3a): feste Zellen in Festbreitenschrift, Felder als Knoepfe;
/// Antippen wechselt „?“ -> erste Option -> naechste ... -> wieder „?“. Darunter „Ausgefüllt: x von n Zeilen“.
/// </summary>
public sealed class TabelleBrett : Brett
{
    private readonly List<(int Zeile, int Spalte, string Soll, List<string> Optionen)> _felder;
    private readonly string?[] _wahl;

    public TabelleBrett(PyObjekt auftrag, PyObjekt inhalt) : base(auftrag, inhalt)
    {
        _felder = Aufgabenformen.Felder(auftrag);
        _wahl = new string?[_felder.Count];
        Malen();
    }

    public override bool Fertig => _wahl.All(w => w is not null);

    public override object? Antwort => _wahl.Select(w => (object?)w).ToList();

    /// <summary>Naechster Wert eines Feldes: ? -> erste Option -> ... -> letzte -> ?.</summary>
    internal static string? Weiter(string? jetzt, IReadOnlyList<string> optionen)
    {
        var i = jetzt is null ? -1 : optionen.ToList().IndexOf(jetzt);
        return i + 1 < optionen.Count ? optionen[i + 1] : null;
    }

    internal void Tippen(int feld)
    {
        if (Gesperrt)
        {
            return;
        }
        _wahl[feld] = Weiter(_wahl[feld], _felder[feld].Optionen);
        Malen();
    }

    /// <summary>„Ausgefüllt: 5 von 8 Zeilen“ (eine Lücke je Zeile) oder „… Feldern“.</summary>
    internal string Zusammenfassung()
    {
        var jeZeile = _felder.GroupBy(f => f.Zeile).All(g => g.Count() == 1);
        if (jeZeile)
        {
            return "Ausgefüllt: " + _wahl.Count(w => w is not null) + " von " + _felder.Count + " Zeilen";
        }
        return "Ausgefüllt: " + _wahl.Count(w => w is not null) + " von " + _felder.Count + " Feldern";
    }

    protected override IEnumerable<Control?> Bauen()
    {
        var spalten = Liste(Auftrag["spalten"]).Select(Py.Str).ToList();
        var zeilen = Liste(Auftrag["zeilen"]).Select(Liste).ToList();
        var feldSpalten = _felder.Select(f => f.Spalte).ToHashSet();
        var g = new Grid { ColumnSpacing = 6, RowSpacing = 6 };
        foreach (var _ in spalten)
        {
            g.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }
        for (var r = 0; r <= zeilen.Count; r++)
        {
            g.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
        }
        for (var s = 0; s < spalten.Count; s++)
        {
            var k = T(spalten[s], 12, feldSpalten.Contains(s) ? "accent" : "text_dim", true);
            k.TextWrapping = TextWrapping.Wrap;
            Grid.SetColumn(k, s);
            g.Children.Add(k);
        }
        var nummer = 0;
        for (var r = 0; r < zeilen.Count; r++)
        {
            for (var s = 0; s < spalten.Count; s++)
            {
                Control zelle;
                if (zeilen[r][s] is string text)
                {
                    var c = new TextBlock { Text = text, FontFamily = Festbreite.Schrift, FontSize = 13 * Schrift.Faktor, TextWrapping = TextWrapping.Wrap };
                    c.Farbe(TextBlock.ForegroundProperty, "Pinsel.text_soft");
                    zelle = Flaeche(c, "card_alt", "border", ecken: 6, innen: new Thickness(8, 4));
                    zelle.Name = "Zeile " + (r + 1) + ", " + spalten[s] + ": " + text;
                }
                else
                {
                    var f = nummer++;
                    var wahl = _wahl[f];
                    var soll = _felder[f].Soll;
                    var art = !Gesperrt ? (wahl is null ? "ghost" : "primary") : wahl == soll ? "success" : "danger";
                    var anzeige = Gesperrt && wahl != soll ? (wahl ?? "?") + " → " + soll : wahl ?? "?";
                    zelle = Knopf(anzeige, Gesperrt ? null : () => Tippen(f), art, 34);
                    var zustand = Gesperrt ? (wahl == soll ? "richtig" : "falsch, richtig ist " + soll) : wahl is null ? "noch leer" : wahl;
                    zelle.Name = "Zeile " + (r + 1) + ", " + spalten[s] + ": " + (Gesperrt ? (wahl ?? "leer") + ", " : "") + zustand;
                }
                Grid.SetRow(zelle, r + 1);
                Grid.SetColumn(zelle, s);
                g.Children.Add(zelle);
            }
        }
        yield return g;
        yield return T(Zusammenfassung(), 13, "text_dim");
    }
}

/// <summary>
/// Schritt-Text links, Knoepfe rechts; passt das laengste Wort des Textes neben den Knoepfen nicht einmal in der
/// kleinsten Schrift (Handy schmal), stehen die Knoepfe darunter (Layoutpruefung: „Stationssyste|m“ am Handy 384 breit
/// mit Schrift „sehr gross“). So wird nie ein Wort getrennt.
/// </summary>
public sealed class NebenOderUnter : Panel
{
    public const double Abstand = 10;
    public const double AbstandUnter = 6;

    public NebenOderUnter(Control text, Control knoepfe)
    {
        Text = text;
        Knoepfe = knoepfe;
        text.VerticalAlignment = VerticalAlignment.Center;
        Children.Add(text);
        Children.Add(knoepfe);
    }

    public Control Text { get; }

    public Control Knoepfe { get; }

    /// <summary>Stehen die Knoepfe gerade unter dem Text (vom Godot-Teil beim Anordnen gesetzt, wie die App)?</summary>
    public bool Unter { get; set; }
}
