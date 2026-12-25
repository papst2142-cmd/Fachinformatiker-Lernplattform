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
    /// EE-W11: Symbol "Arkade" (Spielautomat) im Stil von Satz 3 (Form, Grund, Akzent wie "SPIEL"): Gehaeuse mit Bildschirm,
    /// Steuerknueppel und zwei Knoepfen, darunter die Bodenleiste. Satz 3 hat kein Arkade-Symbol; der Core bleibt unveraendert.
    /// </summary>
    private const string Knueppel = "M9.4 13.2h1.2v2.6H9.4zM10 10.9a1.3 1.3 0 1 1 0 2.6a1.3 1.3 0 1 1 0-2.6z";

    public static Texture2D Automat(Color form, Color akzent, Color grund, int groesse)
    {
        var svg = $"<svg xmlns='http://www.w3.org/2000/svg' width='{groesse}' height='{groesse}' viewBox='0 0 24 24'>"
            + $"<path fill='{Hex(form)}' d='M6 2.5h12V9l1.5 2.5v9h-15v-9L6 9z'/>"
            + $"<path fill='{Hex(grund)}' d='M8 4.5h8v5.5H8zM13.4 13.6h1.5v1.5h-1.5zM15.7 13.6h1.5v1.5h-1.5zM11 17.4h2v1.6h-2z'/>"
            // Steuerknueppel wie ein Akzent von Satz 3: erst ein Spalt in der Grundfarbe, dann der Akzent (sonst kaum sichtbar)
            + $"<path fill='none' stroke='{Hex(grund)}' stroke-width='{SymbolSatz.AkzentSpalt.ToString(CultureInfo.InvariantCulture)}' stroke-linejoin='round' d='{Knueppel}'/>"
            + $"<path fill='{Hex(akzent)}' d='{Knueppel}M1.5 20.5h21v1.7h-21z'/>"
            + "</svg>";
        return AusSvg(svg, string.Join("|", "AUTOMAT", Hex(form), Hex(akzent), Hex(grund), groesse, Skala));
    }

    /// <summary>Einfarbiges Symbol aus einem Pfad (Lupe).</summary>
    public static Texture2D Pfad(string pfad, Color farbe, int groesse) =>
        AusSvg($"<svg xmlns='http://www.w3.org/2000/svg' width='{groesse}' height='{groesse}' viewBox='0 0 24 24'><path fill='{Hex(farbe)}' d='{pfad}'/></svg>",
            "pfad|" + pfad.GetHashCode(StringComparison.Ordinal) + Hex(farbe) + groesse + Skala);
}
