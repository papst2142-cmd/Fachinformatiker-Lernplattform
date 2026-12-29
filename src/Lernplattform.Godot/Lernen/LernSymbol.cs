using System.Globalization;
using System.Text;
using Godot;
using Lernplattform.Core.Design;

namespace Lernplattform.GodotLernen;

/// <summary>
/// Weisung EE-W2: die zweifarbigen Symbole der App (Satz 3, <see cref="SymbolSatz.Satz3"/> im Core, gezeichnet in der App von
/// Views/SatzSymbol.cs) in Godot: dieselben Pfade als SVG, Godot rastert sie fertig (Image.LoadSvgFromString). Form = Grundfarbe,
/// Akzent = accent2 mit Spalt 1,5 in der Flaeche darunter, Grund = ausgespart, Linie = ausgesparte Linie mit runden Enden.
/// Die App liest Pfade wie Avalonia: ohne Vorsatz gerade-ungerade (EvenOdd), "F1" = nicht null (NonZero).
/// </summary>
internal static class LernSymbol
{
    private static readonly Dictionary<string, Texture2D> Vorrat = new(StringComparer.Ordinal);

    /// <summary>Lupe der Kopfleiste (App: Material-Zeichen search_rounded aus Assets/Fonts/fisi_symbole.otf, Material Icons Apache-2.0,
    /// hier derselbe Umriss als Pfad im Raster 24).</summary>
    /// <summary>A 1.68.2 (EE-W49, Bild alt|neu): X "Programm beenden" oben rechts am Handy wie die App (Material close_rounded, Apache-2.0).</summary>
    public const string Schliessen = "M18.3 5.71a.996.996 0 0 0-1.41 0L12 10.59 7.11 5.7A.996.996 0 1 0 5.7 7.11L10.59 12 5.7 16.89a.996.996 0 1 0 1.41 1.41L12 13.41l4.89 4.89a.996.996 0 1 0 1.41-1.41L13.41 12l4.89-4.89c.38-.38.38-1.02 0-1.4z";

    public const string Lupe = "M15.515625 14.015625H14.71875L14.4375 13.734375C15.609375 12.328125 16.265625 10.40625 15.890625 8.390625C15.421875 5.625 13.125 3.375 10.3125 3.046875C6.09375 2.53125 2.53125 6.09375 3.046875 10.3125C3.375 13.125 5.625 15.421875 8.390625 15.890625C10.40625 16.265625 12.328125 15.609375 13.734375 14.4375L14.015625 14.71875V15.515625L18.234375 19.734375C18.65625 20.15625 19.3125 20.15625 19.734375 19.734375C20.15625 19.359375 20.15625 18.65625 19.734375 18.28125L15.515625 14.015625ZM9.515625 14.015625C7.03125 14.015625 5.015625 12.0 5.015625 9.515625C5.015625 7.03125 7.03125 5.015625 9.515625 5.015625C12.0 5.015625 14.015625 7.03125 14.015625 9.515625C14.015625 12.0 12.0 14.015625 9.515625 14.015625Z";

    public static Texture2D AusSvg(string svg, string schluessel)
    {
        if (!Vorrat.TryGetValue(schluessel, out var t))
        {
            var bild = new Image();
            bild.LoadSvgFromString(svg, Skala);
            var tex = ImageTexture.CreateFromImage(bild);
            // Raster in Skala-Bildpunkten, Groesse aber in logischen Punkten: sonst vergroessert ContentScaleFactor das Symbol
            // ein zweites Mal (150 %: Auswahlkreis 45 statt 30 Bildpunkte, Fund Bildpaar 150 %)
            if (Skala != 1)
            {
                tex.SetSizeOverride(new Vector2I((int)Math.Round(bild.GetWidth() / Skala), (int)Math.Round(bild.GetHeight() / Skala)));
            }
            t = tex;
            Vorrat[schluessel] = t;
        }
        return t;
    }

    /// <summary>Rasterfaktor (Skala der Probe, damit Symbole bei 150 % scharf bleiben).</summary>
    public static float Skala { get; set; } = 1;

    private static string Hex(Color c) => "#" + c.ToHtml(false);

    private static (string Regel, string Pfad) Regel(string pfad) =>
        pfad.StartsWith("F1", StringComparison.Ordinal) ? ("nonzero", pfad[2..].TrimStart())
        : pfad.StartsWith("F0", StringComparison.Ordinal) ? ("evenodd", pfad[2..].TrimStart()) : ("evenodd", pfad);

    /// <summary>Symbol <paramref name="name"/> aus Satz 3 in <paramref name="groesse"/> Punkten.</summary>
    public static Texture2D Satz(string name, Color form, Color akzent, Color grund, int groesse)
    {
        var teile = SymbolSatz.Satz3[name];
        var svg = new StringBuilder().Append(CultureInfo.InvariantCulture, $"<svg xmlns='http://www.w3.org/2000/svg' width='{groesse}' height='{groesse}' viewBox='0 0 24 24'>");
        var spalt = SymbolSatz.AkzentSpalt.ToString(CultureInfo.InvariantCulture);
        foreach (var teil in teile)
        {
            var (regel, pfad) = Regel(teil.Pfad);
            switch (teil.Art)
            {
                case SymbolTeilArt.Form:
                    svg.Append($"<path fill-rule='{regel}' fill='{Hex(form)}' d='{pfad}'/>");
                    break;
                case SymbolTeilArt.Akzent:
                    svg.Append($"<path fill='none' stroke='{Hex(grund)}' stroke-width='{spalt}' stroke-linejoin='round' d='{pfad}'/>");
                    svg.Append($"<path fill-rule='{regel}' fill='{Hex(akzent)}' d='{pfad}'/>");
                    break;
                case SymbolTeilArt.Grund:
                    svg.Append($"<path fill-rule='{regel}' fill='{Hex(grund)}' d='{pfad}'/>");
                    break;
                case SymbolTeilArt.Linie:
                    svg.Append(CultureInfo.InvariantCulture, $"<path fill='none' stroke='{Hex(grund)}' stroke-width='{teil.Breite}' stroke-linecap='round' d='{pfad}'/>");
                    break;
            }
        }
        svg.Append("</svg>");
        return AusSvg(svg.ToString(), string.Join("|", name, Hex(form), Hex(akzent), Hex(grund), groesse, Skala));
    }

    /// <summary>
    /// EE-W11/EE-W12 Fund 2: Symbol "Arkade" als klarer Spielautomat im Stil von Satz 3 (Form, Grund, Akzent wie "SPIEL"): Kopfschild
    /// oben, Gehaeuse mit Bildschirm (darin eine Pixel-Figur), vorstehendes Bedienpult mit Steuerknueppel und zwei Knoepfen, Muenzschlitz.
    /// Satz 3 hat kein Arkade-Symbol; der Core bleibt unveraendert.
    /// </summary>
    public static Texture2D Automat(Color form, Color akzent, Color grund, int groesse)
    {
        const string Gehaeuse = "M5 1.5h14v4h-1.2v7l2.7 2.5V22.5h-17V15l2.7-2.5v-7H5z";
        const string Aussparung = "M7 2.7h10v1.6H7zM8 6.6h8v5.2H8zM5.6 15.7h12.8v1H5.6zM11 18.6h2v2.6h-2z";
        const string Bedien = "M8.3 13.4h1v2.1h-1zM8.8 11.9a1 1 0 1 1 0 2a1 1 0 1 1 0-2zM14.2 14.1a.85 .85 0 1 1 0 1.7a.85 .85 0 1 1 0-1.7zM16.2 14.1a.85 .85 0 1 1 0 1.7a.85 .85 0 1 1 0-1.7z";
        const string Figur = "M10.5 7.6h3v.9h1v1.8h-.9v.8h-.9v-.8h-1.4v.8h-.9v-.8h-.9V8.5h1z";
        return Zweifarbig("AUTOMAT", Gehaeuse, Aussparung, Bedien + Figur, form, akzent, grund, groesse);
    }

    /// <summary>
    /// EE-W12 Fund 3: eigenes Symbol je Arkade-Spiel (bis das Paket ein Kartenbild aus dem Spiel mitbringt): "NEUSTART" Raumstation mit
    /// Ring und Sonnensegeln, in der Mitte das Licht; "LICHTLEITER" Wasser mit Wellen, darin das Kabel mit dem Lichtfunken.
    /// </summary>
    public static Texture2D Spiel(string symbol, Color form, Color akzent, Color grund, int groesse) => symbol switch
    {
        "NEUSTART" => Zweifarbig(symbol,
            "M12 3.5a8.5 8.5 0 1 1 0 17a8.5 8.5 0 1 1 0-17zM.8 10.3h3v3.4h-3zM20.2 10.3h3v3.4h-3z",
            "M12 6.3a5.7 5.7 0 1 1 0 11.4a5.7 5.7 0 1 1 0-11.4zM3.8 11.4h.8v1.2h-.8zM19.4 11.4h.8v1.2h-.8z",
            "M12 7.6l1.3 3.1 3.1 1.3-3.1 1.3-1.3 3.1-1.3-3.1-3.1-1.3 3.1-1.3z", form, akzent, grund, groesse),
        "LICHTLEITER" => Zweifarbig(symbol,
            "M5 2.5h14a3 3 0 0 1 3 3v13a3 3 0 0 1-3 3H5a3 3 0 0 1-3-3v-13a3 3 0 0 1 3-3z",
            "M4 6.4c2-1.4 3.3-1.4 5.3 0s3.3 1.4 5.3 0s3.3-1.4 5.4 0v1.3c-2.1-1.4-3.4-1.4-5.4 0s-3.3 1.4-5.3 0S6 6.3 4 7.7zM3.5 15.6h6.6c1.2 0 1.6-1 2.4-2.2s1.5-2 2.9-2H20.5v1.4H15.4c-.8 0-1.2.6-1.8 1.6c-.9 1.5-1.6 2.6-3.5 2.6H3.5z",
            "M17.6 9.3l1.4 2.8h-1.3l.9 3.4-2.9-4h1.3l-.8-2.2z", form, akzent, grund, groesse),
        _ => Automat(form, akzent, grund, groesse),
    };

    /// <summary>Symbol aus Form, ausgesparter Flaeche (Grund) und Akzent (mit Spalt in der Grundfarbe wie Satz 3).</summary>
    private static Texture2D Zweifarbig(string name, string form_, string grund_, string akzent_, Color form, Color akzent, Color grund, int groesse)
    {
        var spalt = SymbolSatz.AkzentSpalt.ToString(CultureInfo.InvariantCulture);
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='{groesse}' height='{groesse}' viewBox='0 0 24 24'>"
            + $"<path fill='{Hex(form)}' d='{form_}'/>"
            + $"<path fill='{Hex(grund)}' d='{grund_}'/>"
            + $"<path fill='none' stroke='{Hex(grund)}' stroke-width='{spalt}' stroke-linejoin='round' d='{akzent_}'/>"
            + $"<path fill='{Hex(akzent)}' d='{akzent_}'/>"
            + "</svg>";
        return AusSvg(svg, string.Join("|", name, Hex(form), Hex(akzent), Hex(grund), groesse, Skala));
    }

    /// <summary>Einfarbiges Symbol aus einem Pfad (Lupe).</summary>
    public static Texture2D Pfad(string pfad, Color farbe, int groesse) =>
        AusSvg($"<svg xmlns='http://www.w3.org/2000/svg' width='{groesse}' height='{groesse}' viewBox='0 0 24 24'><path fill='{Hex(farbe)}' d='{pfad}'/></svg>",
            "pfad|" + pfad.GetHashCode(StringComparison.Ordinal) + Hex(farbe) + groesse + Skala);
}
