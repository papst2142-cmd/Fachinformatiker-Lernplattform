using Godot;
using B = Stadtbau.Bausteine;

namespace Stadtbau.GodotWerkzeug.Flaeche;

/// <summary>
/// Schriften und Textbreiten der Bedienflaeche. Gemessen und gezeichnet wird immer mit derselben ganzen Bildpunktgroesse, dann
/// passt jede gemessene Breite genau zum Bild. Geformte Texte bleiben im Vorrat, weil die Anordnung dieselben Texte oft fragt.
/// </summary>
internal sealed class Schriften : B.ITextmesser
{
    private const int Hoechstens = 6000;

    private readonly TextServer _ts = TextServerManager.GetPrimaryInterface();
    private readonly FontFile _normal, _fett, _symbole, _fest;
    private readonly Dictionary<(string Text, int Schrift, int Px), (Rid Form, double Breite)> _vorrat = [];

    public Schriften()
    {
        _symbole = Laden("fisi_symbole.otf");
        _fest = Laden("JetBrainsMono-Regular.ttf", _symbole);
        _normal = Laden("Roboto-Regular.ttf", _symbole, _fest);
        _fett = Laden("Roboto-Bold.ttf", _symbole, _fest);
    }

    /// <summary>Bildpunkte je Punkt des Fensters (vor der Anordnung setzen).</summary>
    public double Massstab { get; set; } = 1;

    private static FontFile Laden(string datei, params Font[] ersatz) => new()
    {
        Data = Quelle.Lesen("schrift/" + datei) ?? throw new InvalidOperationException("Schrift fehlt: " + datei),
        Antialiasing = TextServer.FontAntialiasing.Gray,
        Hinting = TextServer.Hinting.None,
        SubpixelPositioning = TextServer.SubpixelPositioning.OneQuarter,
        KeepRoundingRemainders = true,
        AllowSystemFallback = true,
        Fallbacks = [.. ersatz],
    };

    private static int Nummer(B.Typeface s) => s.FontFamily.Name switch { "Symbole" => 2, "Fest" => 3, _ => s.Fett ? 1 : 0 };

    public FontFile Datei(B.Typeface schrift) => Nummer(schrift) switch { 1 => _fett, 2 => _symbole, 3 => _fest, _ => _normal };

    private (Rid Form, double Breite) Formen(string text, B.Typeface schrift, int px)
    {
        var schluessel = (text, Nummer(schrift), px);
        if (_vorrat.TryGetValue(schluessel, out var da))
        {
            return da;
        }
        if (_vorrat.Count >= Hoechstens)
        {
            Leeren();
        }
        var datei = Datei(schrift);
        var form = _ts.CreateShapedText();
        _ts.ShapedTextAddString(form, text, datei.GetRids(), px);
        return _vorrat[schluessel] = (form, _ts.ShapedTextGetWidth(form));
    }

    public void Leeren()
    {
        foreach (var (form, _) in _vorrat.Values)
        {
            _ts.FreeRid(form);
        }
        _vorrat.Clear();
    }

    public static int Px(double groesse, double massstab) => Math.Max(1, (int)Math.Round(groesse * massstab));

    public double Breite(string text, B.Typeface schrift, double groesse) =>
        text.Length == 0 ? 0 : Formen(text, schrift, Px(groesse, Massstab)).Breite / Massstab;

    /// <summary>Zeilenmass aus den Schriftdateien (Roboto 2400/1900 von 2048, JetBrains Mono 1320/1020 von 1000).</summary>
    public (double Hoehe, double Grundlinie) Zeile(B.Typeface schrift, double groesse) =>
        schrift.FontFamily.Name == "Fest" ? (groesse * 1.32, groesse * 1.02) : (groesse * 1.171875, groesse * 0.927734375);

    /// <summary>Text auf seine Grundlinie zeichnen (Ort in Bildpunkten).</summary>
    public void Zeichnen(Rid ziel, string text, B.Typeface schrift, double groesse, double massstab, Vector2 ort, Color farbe) =>
        _ts.ShapedTextDraw(Formen(text, schrift, Px(groesse, massstab)).Form, ziel, new Vector2(ort.X, Mathf.Round(ort.Y)), -1, -1, farbe);
}
