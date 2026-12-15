using Lernplattform.Core.Daten;

namespace Lernplattform.GodotTeil.TafelModell;

// Phase 2 Teil P2-C (Weisung GP-59 Antwort 4b): die Tafel des alten Spiels im Godot-Teil. Die Seiten der App-Tafel
// (src/Lernplattform.App/Spiel/Tafel/SpielTafel*.cs) bauen Avalonia-Steuerelemente; hier stehen dieselben Bausteine ohne
// Oberflaeche (gleiche Namen und Eigenschaften wie bei Avalonia, nur der Teil, den die Tafel nutzt). So sind die Seiten im
// Godot-Teil Zeile fuer Zeile dieselben (gleiche Texte, Knoepfe, Reihenfolge), und der Godot-Teil zeichnet nur diesen Baum
// (Haupt.SpielTafel*.cs). Ohne Godot und ohne Avalonia: Tests in Lernplattform.Tests (GodotP2Tafel*Tests).

public enum HorizontalAlignment { Stretch, Left, Center, Right }

public enum VerticalAlignment { Stretch, Top, Center, Bottom }

public enum TextAlignment { Left, Center, Right }

public readonly record struct Thickness(double Left, double Top, double Right, double Bottom)
{
    public Thickness(double alle) : this(alle, alle, alle, alle) { }

    public Thickness(double waagrecht, double senkrecht) : this(waagrecht, senkrecht, waagrecht, senkrecht) { }
}

/// <summary>Runde Ecken (CornerRadius der App, nur ein Wert).</summary>
public readonly record struct CornerRadius(double Wert)
{
    public static implicit operator double(CornerRadius r) => r.Wert;
}

/// <summary>Farbe setzen wie die App (<c>.Farbe(Border.BackgroundProperty, "Pinsel.card")</c>).</summary>
public static class FarbeSetzen
{
    public static T Farbe<T>(this T c, string eigenschaft, string farbe) where T : Control
    {
        switch (c, eigenschaft)
        {
            case (Border b, "Background"):
                b.Background = farbe;
                break;
            case (Border b, "BorderBrush"):
                b.BorderBrush = farbe;
                break;
            case (TextBlock t, "Foreground"):
                t.Farbe = farbe;
                break;
            case (TextBox e, "BorderBrush"):
                e.BorderBrush = farbe;
                break;
            case (Button k, "Background"):
                k.Hintergrund = farbe;
                break;
            default:
                throw new ArgumentException("Farbe: " + eigenschaft + " an " + c.GetType().Name);
        }
        return c;
    }
}

/// <summary>Grundbaustein wie Avalonia.Controls.Control (nur Layout-Angaben; gezeichnet wird im Godot-Teil).</summary>
public abstract class Control
{
    public bool IsVisible { get; set; } = true;

    public Thickness Margin { get; set; }

    public HorizontalAlignment HorizontalAlignment { get; set; }

    public VerticalAlignment VerticalAlignment { get; set; }

    public double Width { get; set; } = double.NaN;

    public double Height { get; set; } = double.NaN;

    public double MinWidth { get; set; }

    public double MaxWidth { get; set; } = double.PositiveInfinity;

    public double MinHeight { get; set; }

    public double Opacity { get; set; } = 1;

    /// <summary>Name fuer den Screenreader (AutomationProperties.Name).</summary>
    public string? Name { get; set; }

    public object? Tag { get; set; }

    /// <summary>Im Godot-Teil gibt es keinen Eltern-Verweis (der Baum wird bei jedem Zeichnen neu gelesen).</summary>
    public Control? Parent => null;

    /// <summary>Spalte/Zeile in einem <see cref="Grid"/>.</summary>
    internal int Spalte;
    internal int Reihe;
    internal int SpaltenSpanne = 1;
    internal int ReihenSpanne = 1;

    /// <summary>Alle Kinder (fuer Zeichnen und Tests).</summary>
    public virtual IEnumerable<Control> Kinder => [];
}

/// <summary>Text (ui.text): Groesse in Punkten bei Schrift „Normal“, Farbe als Name der Farbwelt, Hexwert oder Schluessel.</summary>
public sealed class TextBlock : Control
{
    public const string ForegroundProperty = "Foreground";

    public string Text { get; set; } = "";

    public double Groesse { get; set; } = 14;

    public string Farbe { get; set; } = "text";

    public bool Fett { get; set; }

    public TextAlignment TextAlignment { get; set; }

    public TextWrapping TextWrapping { get; set; } = TextWrapping.Wrap;

    public TextTrimming TextTrimming { get; set; }

    /// <summary>null = Schrift der App; <see cref="Festbreite.Schrift"/> = Festbreite.</summary>
    public string? FontFamily { get; set; }

    public double FontSize { get => Groesse; set => Groesse = value; }

    public string Foreground { get => Farbe; set => Farbe = value; }

    /// <summary>Text aus Teilen mit eigener Farbe (statt <see cref="Text"/>).</summary>
    public List<Run>? Inlines { get; set; }

    /// <summary>Wie TafelText der App: das laengste Wort wird nie getrennt (Text wird bis Stufe Normal kleiner).</summary>
    public bool WortGanz { get; set; } = true;
}

/// <summary>Knopf (ui.GradientButton, Pille): Art "primary", "accent", "success", "danger", "ghost"; Hoehe wie am Handy.</summary>
public sealed class Button : Control
{
    /// <summary>Wie Avalonia: ein Knopf steht links in seiner natuerlichen Breite (nicht gestreckt).</summary>
    public Button() => HorizontalAlignment = HorizontalAlignment.Left;

    public string Text { get; set; } = "";

    public string Art { get; set; } = "primary";

    public double Hoehe { get; set; } = 46;

    public bool IsEnabled { get; set; } = true;

    public Action? Klick { get; set; }

    /// <summary>Pille einer <see cref="Pillen"/>-Gruppe (aktiv = gewaehlt).</summary>
    public bool Pille { get; set; }

    public const string BackgroundProperty = "Background";

    /// <summary>Eigene Flaeche (Farbe oder Verlauf "Verlauf.x"); null = nach <see cref="Art"/>.</summary>
    public string? Hintergrund { get; set; }

    public bool Aktiv { get; set; }
}

public abstract class Panel : Control
{
    public List<Control> Children { get; } = [];

    public override IEnumerable<Control> Kinder => Children;
}

/// <summary>Untereinander (oder nebeneinander mit <see cref="Waagrecht"/>), Abstand <see cref="Spacing"/>.</summary>
public class StackPanel : Panel
{
    public double Spacing { get; set; }

    public Orientation Orientation { get; set; }

    public bool Waagrecht => Orientation == Orientation.Horizontal;
}

/// <summary>ft.Row(wrap=True): nebeneinander, bei Platzmangel in die naechste Zeile.</summary>
public class WrapPanel : Panel
{
}

/// <summary>Raster wie Avalonia.Grid: Spalten/Zeilen "Auto", "*", "2*" oder feste Zahl.</summary>
public sealed class Grid : Panel
{
    public ColumnDefinitions ColumnDefinitions { get; set; } = [];

    public RowDefinitions RowDefinitions { get; set; } = [];

    public double ColumnSpacing { get; set; }

    public double RowSpacing { get; set; }

    public static List<string> Teile(string definition) => [.. definition.Split(',', StringSplitOptions.TrimEntries)];

    public static void SetColumn(Control c, int spalte) => c.Spalte = spalte;

    public static void SetRow(Control c, int reihe) => c.Reihe = reihe;

    public static void SetColumnSpan(Control c, int n) => c.SpaltenSpanne = n;

    public static void SetRowSpan(Control c, int n) => c.ReihenSpanne = n;

    public static int GetColumn(Control c) => c.Spalte;

    public static int GetRow(Control c) => c.Reihe;

    public static int GetColumnSpan(Control c) => c.SpaltenSpanne;

    public static int GetRowSpan(Control c) => c.ReihenSpanne;
}

/// <summary>Flaeche mit Rand und runden Ecken (ft.Container), mit <see cref="Klick"/> antippbar (ui.as_button).</summary>
public class Border : Control
{
    public const string BackgroundProperty = "Background";
    public const string BorderBrushProperty = "BorderBrush";

    public Control? Child { get; set; }

    public string? Background { get; set; }

    /// <summary>Verlauf von links nach rechts (Farben wie <see cref="Background"/>).</summary>
    public (string Von, string Bis)? Verlauf { get; set; }

    public string? BorderBrush { get; set; }

    public Thickness BorderThickness { get; set; }

    public double CornerRadius { get; set; }

    public Thickness Padding { get; set; }

    public Action? Klick { get; set; }

    public override IEnumerable<Control> Kinder => Child is null ? [] : [Child];
}

/// <summary>ui.Card mit Kopf (Strich in der Akzentfarbe, Titel gross geschrieben, Unterschrift, Aktion rechts).</summary>
public sealed class Karte : Border
{
    public string Titel { get; set; } = "";

    public string? Unter { get; set; }

    public string Akzent { get; set; } = "accent";

    public Control? Aktion { get; set; }

    public override IEnumerable<Control> Kinder => Aktion is null ? base.Kinder : [Aktion, .. base.Kinder];
}

/// <summary>
/// Schieber (A 1.62.0, P12-881 Fund 4): ganze Zahl <see cref="Min"/>..<see cref="Max"/> in Stufen zu 1, die Spur zeigt die Farben
/// <see cref="Spur"/> von links nach rechts. Loslassen (oder Tippen auf die Spur) meldet den Wert ueber <see cref="Setzen"/>.
/// </summary>
public sealed class Schieber : Control
{
    public int Min { get; set; }

    public int Max { get; set; } = 100;

    public int Wert { get; set; }

    /// <summary>Farben der Spur gleichmaessig von <see cref="Min"/> bis <see cref="Max"/>.</summary>
    public IReadOnlyList<string> Spur { get; set; } = [];

    public Action<int>? Geaendert { get; set; }

    /// <summary>Wert setzen wie ein Zug am Schieber (begrenzt, meldet <see cref="Geaendert"/>).</summary>
    public void Setzen(int wert)
    {
        Wert = Math.Clamp(wert, Min, Max);
        Geaendert?.Invoke(Wert);
    }
}

/// <summary>ui.entry: einzeiliges Eingabefeld mit Hinweis.</summary>
public sealed class TextBox : Control
{
    public string Text { get; set; } = "";

    public string? PlaceholderText { get; set; }

    public const string BorderBrushProperty = "BorderBrush";

    public string? BorderBrush { get; set; }

    public Thickness BorderThickness { get; set; } = new(1);

    public bool IsReadOnly { get; set; }

    public List<string> Classes { get; } = [];

    /// <summary>Text rechts im Feld (Einheit, z. B. „Mbit/s“).</summary>
    public Control? InnerRightContent { get; set; }

    public int MaxLength { get; set; }

    public Action<string>? Geaendert { get; set; }

    /// <summary>Text setzen wie eine Eingabe (meldet <see cref="Geaendert"/>).</summary>
    public void Eintippen(string text)
    {
        Text = MaxLength > 0 && text.Length > MaxLength ? text[..MaxLength] : text;
        Geaendert?.Invoke(Text);
    }
}

/// <summary>ui.PillGroup: genau eine Wahl, Wechsel ruft geaendert.</summary>
public sealed class Pillen : WrapPanel
{
    private readonly Action<string> _geaendert;
    private readonly Dictionary<string, Button> _knoepfe = new(StringComparer.Ordinal);

    public Pillen(IEnumerable<(string Wert, string Text)> optionen, string gewaehlt, Action<string> geaendert)
    {
        _geaendert = geaendert;
        foreach (var (wert, text) in optionen)
        {
            var knopf = new Button { Text = text, Pille = true, Name = text, Hoehe = 0, Margin = new Thickness(0, 0, 8, 8) };
            knopf.Klick = () =>
            {
                if (Wert != wert)
                {
                    Waehle(wert);
                    _geaendert(wert);
                }
            };
            _knoepfe[wert] = knopf;
            Children.Add(knopf);
        }
        Wert = gewaehlt;
        Waehle(gewaehlt);
    }

    public string Wert { get; private set; }

    /// <summary>Auswahl setzen, ohne zu melden.</summary>
    public void Waehle(string wert)
    {
        Wert = wert;
        foreach (var (kennung, knopf) in _knoepfe)
        {
            knopf.Aktiv = kennung == wert;
        }
    }

    public string Text(string wert) => _knoepfe[wert].Text;

    public void Beschriften(string wert, string text) => _knoepfe[wert].Text = _knoepfe[wert].Name = text;
}

/// <summary>ui.GradientBar: Name links, Wert rechts, Balken 8 hoch mit Verlauf.</summary>
public sealed class Balken : Control
{
    public string Titel { get; set; } = "";

    public string Von { get; set; } = "accent";

    public string Bis { get; set; } = "accent";

    /// <summary>Anteil in Promille (0..1000, wie die Spalten der App).</summary>
    public int Anteil { get; set; }

    public string Wert { get; set; } = "";

    public bool Untereinander { get; set; }
}

/// <summary>Formen aus SpielBilder (rect, oval, line, poly) eingepasst in ein Feld (Abzeichen, Grundrisse).</summary>
public sealed class Formen(IReadOnlyList<PyObjekt> formen, double w, double h, double breite, double hoehe) : Control
{
    public IReadOnlyList<PyObjekt> Liste { get; } = formen;

    public double QuellBreite { get; } = w;

    public double QuellHoehe { get; } = h;

    public double Breite { get; } = breite;

    public double Hoehe { get; } = hoehe;
}

/// <summary>avatar(): die Spielfigur im Kreis (SpielBilder.Avatar).</summary>
public sealed class Avatar(PyObjekt? aussehen, double groesse = 96) : Control
{
    public PyObjekt? Aussehen { get; } = aussehen;

    public double Groesse { get; } = groesse;
}

/// <summary>
/// A 1.62.0 (P12-861 E2): die Spielfigur als drehendes 3D-Modell (Koerper, Kleidung, Frisur, Farben) in der Figur-Anlage und im
/// Kleiderschrank; der Godot-Teil zeichnet sie (<c>FigurDrehGodot</c>). <paramref name="groesse"/> = Hoehe in Tafel-Punkten.
/// </summary>
public sealed class FigurDreh(PyObjekt? aussehen, double groesse = 260, bool vornPendeln = false) : Control
{
    public PyObjekt? Aussehen { get; } = aussehen;

    public double Groesse { get; } = groesse;

    /// <summary>
    /// A 1.65.0 (Weisung P12-937 F2, Nico 15.12.2026: Kaufhaus "Ansehen" zeigte die Figur von hinten): die Figur dreht sich nicht
    /// rundum, sondern pendelt langsam um die Vorderseite (Gesicht zur Kamera, hoechstens <see cref="PendelGrad"/> zur Seite).
    /// </summary>
    public bool VornPendeln { get; } = vornPendeln;

    /// <summary>Drehung rundum je Sekunde (Grad), wie seit A 1.62.0.</summary>
    public const float GradJeSekunde = 30f;

    /// <summary>Start der Drehung rundum (Grad, 0 = Gesicht zur Kamera).</summary>
    public const float StartGrad = 20f;

    /// <summary>Groesster Ausschlag beim Pendeln (Grad).</summary>
    public const float PendelGrad = 30f; // 35 Grad gab mit dem Wiegen des Kopfes bis 48 Grad Blick neben der Kamera (Figurpruefung vorschau, Grenze 45)

    /// <summary>Dauer eines ganzen Pendelns hin und zurueck (s).</summary>
    public const float PendelSekunden = 8f;

    /// <summary>Blick der Figur (Grad wie FigurRichtung, 0 = Gesicht zur Kamera) nach <paramref name="sekunden"/> Sekunden.</summary>
    public static float Richtung(bool vornPendeln, double sekunden) => vornPendeln
        ? (float)(PendelGrad * Math.Sin(2 * Math.PI * sekunden / PendelSekunden))
        : (float)((StartGrad + (GradJeSekunde * sekunden)) % 360.0);
}

/// <summary>Inhalt, der sich spaeter tauschen laesst (ContentControl, z. B. die Vorschau der Figur).</summary>
public sealed class ContentControl : Control
{
    public Control? Content { get; set; }

    /// <summary>Meldet einen Tausch (der Godot-Teil zeichnet die Stelle neu).</summary>
    public event Action? Getauscht;

    public void Tauschen(Control neu)
    {
        Content = neu;
        Getauscht?.Invoke();
    }

    public override IEnumerable<Control> Kinder => Content is null ? [] : [Content];
}

/// <summary>Kopfzeile der Tafel (KopfZeile der App): Krumen links, rechts Geld und „Zurück“; passt es nicht, untereinander.</summary>
public sealed class KopfZeile(Control links, Control rechts, double abstand) : Control
{
    public Control Links { get; } = links;

    public Control Rechts { get; } = rechts;

    public double Abstand { get; } = abstand;

    public override IEnumerable<Control> Kinder => [Links, Rechts];
}

/// <summary>Kreis mit Haken (Material Icon CHECK_CIRCLE) oder Kreuz (CANCEL), wie das Zeichen der App (Kreditpruefung).</summary>
public sealed class Symbol : Control
{
    public bool Haken { get; set; }

    public string Farbe { get; set; } = "text";
}

/// <summary>Pfeil nach rechts (chevron_right), offen um 90 Grad gedreht (expand_more).</summary>
public sealed class Pfeil : Control
{
    public string Farbe { get; set; } = "text";

    public bool Offen { get; set; }
}

/// <summary>Liniendiagramm (LinienDiagramm der App): Beschriftungen unten, Werte als Linie, Hoehe fest.</summary>
public sealed class LinienDiagramm(double hoehe, string linie) : Control
{
    public double Hoehe { get; } = hoehe;

    public string Linie { get; } = linie;

    public IReadOnlyList<string> Beschriftungen { get; private set; } = [];

    public string Titel { get; private set; } = "";

    public IReadOnlyList<double> Werte { get; private set; } = [];

    public double? Fest { get; private set; }

    public (double Wert, string Text)? Ziel { get; private set; }

    public void Daten(IReadOnlyList<string> beschriftungen, string name, IReadOnlyList<double> werte, double? fest = null, (double Wert, string Text)? ziel = null)
    {
        Beschriftungen = beschriftungen;
        Titel = name;
        Werte = werte;
        Fest = fest;
        Ziel = ziel;
    }
}

/// <summary>Werkzeuge fuer Tests und den Godot-Teil.</summary>
public static class Baum
{
    /// <summary>Alle sichtbaren Teile in Lesereihenfolge (Tiefe zuerst).</summary>
    public static IEnumerable<Control> Alle(Control wurzel)
    {
        if (!wurzel.IsVisible)
        {
            yield break;
        }
        yield return wurzel;
        foreach (var kind in wurzel.Kinder)
        {
            foreach (var c in Alle(kind))
            {
                yield return c;
            }
        }
    }

    /// <summary>Alle sichtbaren Texte (Text, Karten-Titel, Knoepfe, Balken) in Lesereihenfolge.</summary>
    public static IEnumerable<string> Texte(Control wurzel)
    {
        foreach (var c in Alle(wurzel))
        {
            switch (c)
            {
                case TextBlock t:
                    yield return t.Text;
                    break;
                case Button b:
                    yield return b.Text;
                    break;
                case Karte k:
                    yield return Core.Texte.Beschriftungen.Gross(k.Titel);
                    if (!string.IsNullOrEmpty(k.Unter))
                    {
                        yield return k.Unter!;
                    }
                    break;
                case Balken b:
                    yield return b.Titel;
                    yield return b.Wert;
                    break;
                case TextBox e:
                    yield return e.Text.Length > 0 ? e.Text : e.PlaceholderText ?? "";
                    break;
            }
        }
    }

    /// <summary>Den ersten sichtbaren Knopf mit diesem Text (Tests, Spieltest).</summary>
    public static Button? Knopf(IEnumerable<Control> teile, string text) =>
        teile.SelectMany(Alle).OfType<Button>().FirstOrDefault(b => b.Text == text);
}

// ---------- weitere Avalonia-Namen, die die Seiten der App-Tafel nutzen (nur Daten, gezeichnet im Godot-Teil) ----------

public enum Orientation { Vertical, Horizontal }

public enum TextWrapping { Wrap, NoWrap }

public enum TextTrimming { None, CharacterEllipsis }

public enum ScrollBarVisibility { Disabled, Auto, Hidden, Visible }

public enum GridUnitType { Auto, Pixel, Star }

public readonly record struct GridLength(double Value, GridUnitType GridUnitType)
{
    public static GridLength Auto => new(1, GridUnitType.Auto);

    public static GridLength Star => new(1, GridUnitType.Star);

    public GridLength(double pixel) : this(pixel, GridUnitType.Pixel) { }

    /// <summary>Schreibweise wie in einer Definition ("Auto", "*", "2*", "34").</summary>
    public override string ToString() => GridUnitType switch
    {
        GridUnitType.Auto => "Auto",
        GridUnitType.Star => Value.ToString(System.Globalization.CultureInfo.InvariantCulture) + "*",
        _ => Value.ToString(System.Globalization.CultureInfo.InvariantCulture),
    };
}

public sealed record ColumnDefinition(GridLength Width)
{
    public ColumnDefinition(double wert, GridUnitType art) : this(new GridLength(wert, art)) { }
}

public sealed record RowDefinition(GridLength Height);

/// <summary>Spalten eines <see cref="Grid"/> ("Auto,*,Auto").</summary>
public sealed class ColumnDefinitions : List<string>
{
    public ColumnDefinitions() { }

    public ColumnDefinitions(string definition) : base(Grid.Teile(definition)) { }

    public void Add(ColumnDefinition c) => Add(c.Width.ToString());
}

public sealed class RowDefinitions : List<string>
{
    public RowDefinitions() { }

    public RowDefinitions(string definition) : base(Grid.Teile(definition)) { }

    public void Add(RowDefinition r) => Add(r.Height.ToString());
}

/// <summary>Teil eines Textes mit eigener Farbe (Inlines der App).</summary>
public sealed class Run(string text)
{
    public string Text { get; } = text;

    public string Foreground { get; set; } = "text";
}

/// <summary>Festbreitenschrift (JetBrains Mono wie die App).</summary>
public static class Festbreite
{
    public const string Schrift = "Festbreite";
}

/// <summary>Auswahlliste (ComboBox der App, z. B. Geraet im Rack).</summary>
public sealed class ComboBox : Control
{
    public string? PlaceholderText { get; set; }

    public bool IsEnabled { get; set; } = true;

    public IReadOnlyList<string> ItemsSource { get; set; } = [];

    public int SelectedIndex { get; set; } = -1;

    public event EventHandler? SelectionChanged;

    /// <summary>Wahl wie mit der Maus (meldet <see cref="SelectionChanged"/>).</summary>
    public void Waehlen(int index)
    {
        SelectedIndex = index;
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }
}

/// <summary>Bildlauf um einen Inhalt (im Spiel nur waagrecht, z. B. das Terminal).</summary>
public sealed class ScrollViewer : Control
{
    public Control? Content { get; set; }

    public ScrollBarVisibility HorizontalScrollBarVisibility { get; set; }

    public ScrollBarVisibility VerticalScrollBarVisibility { get; set; } = ScrollBarVisibility.Auto;

    public override IEnumerable<Control> Kinder => Content is null ? [] : [Content];
}

/// <summary>Kleine Helfer wie in der App (Schriftstufe, Screenreader, Beschriftung fuer ein Feld).</summary>
public static class Erweiterungen
{
    /// <summary>Schrift einer Stufe ("Winzig" 11, "Klein" 12, "Normal" 14 ...).</summary>
    public static T Groesse<T>(this T c, string stufe = "Normal") where T : Control
    {
        var pt = stufe switch
        {
            "Winzig" => 11, "Klein" => 12, "Mittel" => 16, "Gross" => 18, "Titel" => 22, "Banner" => 26, "Zahl" => 30, _ => 14,
        };
        if (c is TextBlock t)
        {
            t.Groesse = pt;
        }
        return c;
    }

    public static T Vorlese<T>(this T c, string name) where T : Control
    {
        c.Name = name;
        return c;
    }

    /// <summary>Beschriftung fuer ein Eingabefeld (Screenreader); im Godot-Teil ohne Wirkung.</summary>
    public static T Fuer<T>(this T c, Control feld) where T : Control => c;
}
